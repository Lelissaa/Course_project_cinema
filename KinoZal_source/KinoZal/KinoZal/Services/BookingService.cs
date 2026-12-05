using KinoZal.Data;
using KinoZal.Models;

namespace KinoZal.Services;

/// <summary>
/// Бронирование, оплата, возврат и погашение билетов.
/// Все переходы между состояниями билета выполняются через этот сервис.
/// </summary>
public class BookingService
{
    /// <summary>Сколько держится неоплаченная бронь.</summary>
    public static readonly TimeSpan BookingHoldTime = TimeSpan.FromMinutes(15);

    /// <summary>За сколько минут до начала открывается вход в зал.</summary>
    public static readonly TimeSpan EntryOpensBefore = TimeSpan.FromMinutes(30);

    /// <summary>Максимум мест в одном заказе.</summary>
    public const int MaxSeatsPerOrder = 6;

    /// <summary>Доля оплаченной суммы, начисляемая бонусами.</summary>
    public const decimal BonusRate = 0.05m;

    private readonly DataStore _store;

    public BookingService(DataStore store)
    {
        _store = store;
    }

    public HashSet<(int Row, int Seat)> GetOccupiedSeats(int sessionId)
    {
        ExpireOverdueBookings(DateTime.Now);
        return _store.Data.Tickets
            .Where(t => t.SessionId == sessionId && t.OccupiesSeat)
            .Select(t => (Row: t.Row, Seat: t.SeatNumber))
            .ToHashSet();
    }

    public int GetFreeSeatsCount(Session session)
    {
        var hall = _store.GetHall(session.HallId);
        if (hall == null) return 0;
        return hall.Capacity - GetOccupiedSeats(session.Id).Count;
    }

    /// <summary>Создаёт билеты в состоянии «Забронирован».</summary>
    public List<Ticket> BookSeats(User? user, Session session, IReadOnlyCollection<(int Row, int Seat)> seats)
    {
        if (seats.Count == 0)
            throw new BookingException("Не выбрано ни одного места.");
        if (seats.Count > MaxSeatsPerOrder)
            throw new BookingException($"В одном заказе можно выбрать не более {MaxSeatsPerOrder} мест.");

        DateTime now = DateTime.Now;
        if (session.HasStarted(now))
            throw new BookingException("Сеанс уже начался, бронирование невозможно.");

        var hall = _store.GetHall(session.HallId)
                   ?? throw new BookingException("Зал сеанса не найден.");

        var occupied = GetOccupiedSeats(session.Id);
        foreach (var seat in seats)
        {
            if (!hall.HasSeat(seat.Row, seat.Seat))
                throw new BookingException($"Места «ряд {seat.Row}, место {seat.Seat}» нет в зале.");
            if (occupied.Contains(seat))
                throw new BookingException($"Место «ряд {seat.Row}, место {seat.Seat}» уже занято.");
        }

        int nextId = _store.NextTicketId();
        var tickets = new List<Ticket>();
        foreach (var seat in seats.OrderBy(s => s.Row).ThenBy(s => s.Seat))
        {
            var ticket = new Ticket
            {
                Id = nextId,
                Code = GenerateCode(nextId),
                SessionId = session.Id,
                UserId = user?.Id ?? 0,
                Row = seat.Row,
                SeatNumber = seat.Seat,
                Price = session.GetPrice(hall, seat.Row),
                Status = TicketStatus.Booked,
                CreatedAt = now
            };
            nextId++;
            tickets.Add(ticket);
        }

        _store.Data.Tickets.AddRange(tickets);
        _store.Save();
        return tickets;
    }

    /// <summary>
    /// Подтверждает оплату: билеты переходят в «Оплачен», бонусы списываются и начисляются.
    /// </summary>
    public void ConfirmPayment(IReadOnlyCollection<Ticket> tickets, User? payer, int bonusUsed)
    {
        DateTime now = DateTime.Now;
        ExpireOverdueBookings(now);

        if (tickets.Any(t => t.Status != TicketStatus.Booked))
            throw new BookingException("Часть билетов уже не находится в брони (истёк срок или бронь отменена).");

        decimal total = tickets.Sum(t => t.Price);
        foreach (var ticket in tickets)
            ticket.Pay(now);

        if (payer is Viewer viewer)
        {
            viewer.BonusPoints -= Math.Min(bonusUsed, viewer.BonusPoints);
            decimal paidByCard = total - bonusUsed;
            viewer.BonusPoints += (int)Math.Floor(paidByCard * BonusRate);
        }

        _store.Save();
    }

    /// <summary>Продажа на кассе: бронь и оплата в одной операции.</summary>
    public List<Ticket> SellAtCashDesk(Session session, IReadOnlyCollection<(int Row, int Seat)> seats)
    {
        var tickets = BookSeats(null, session, seats);
        ConfirmPayment(tickets, null, 0);
        return tickets;
    }

    /// <summary>Отмена брони или возврат оплаченного билета до начала сеанса.</summary>
    public void CancelTicket(Ticket ticket)
    {
        var session = _store.GetSession(ticket.SessionId)
                      ?? throw new BookingException("Сеанс не найден.");
        if (session.HasStarted(DateTime.Now))
            throw new BookingException("Сеанс уже начался — вернуть билет нельзя.");
        if (!ticket.IsActive)
            throw new BookingException($"Билет в состоянии «{ticket.Status.ToRussian()}» отменить нельзя.");

        ticket.Cancel();
        _store.Save();
    }

    /// <summary>Событие по времени: аннулирует просроченные брони и освобождает места.</summary>
    public int ExpireOverdueBookings(DateTime now)
    {
        int count = 0;
        foreach (var ticket in _store.Data.Tickets.Where(t => t.Status == TicketStatus.Booked))
        {
            var session = _store.GetSession(ticket.SessionId);
            bool holdExpired = now - ticket.CreatedAt > BookingHoldTime;
            bool sessionStarted = session == null || session.HasStarted(now);
            if (holdExpired || sessionStarted)
            {
                ticket.Expire();
                count++;
            }
        }
        if (count > 0) _store.Save();
        return count;
    }

    public List<Ticket> GetUserTickets(int userId) =>
        _store.Data.Tickets
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .ToList();

    public Ticket? FindByCode(string code) =>
        _store.Data.Tickets.FirstOrDefault(t =>
            string.Equals(t.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Проверяет билет на входе; возвращает null, если пропуск разрешён, иначе причину отказа.</summary>
    public string? CheckEntry(Ticket ticket, DateTime now)
    {
        var session = _store.GetSession(ticket.SessionId);
        var movie = session == null ? null : _store.GetMovie(session.MovieId);
        if (session == null || movie == null)
            return "Сеанс билета не найден.";
        if (ticket.Status != TicketStatus.Paid)
            return $"Билет в состоянии «{ticket.Status.ToRussian()}».";
        if (now < session.StartTime - EntryOpensBefore)
            return $"Вход на сеанс откроется в {(session.StartTime - EntryOpensBefore):HH:mm} {session.StartTime:dd.MM}.";
        if (now > session.GetEndTime(movie))
            return "Сеанс уже закончился.";
        return null;
    }

    /// <summary>Погашение билета на входе в зал.</summary>
    public void UseTicket(Ticket ticket)
    {
        string? reason = CheckEntry(ticket, DateTime.Now);
        if (reason != null)
            throw new BookingException(reason);
        ticket.Use();
        _store.Save();
    }

    private static string GenerateCode(int ticketId)
    {
        string random = Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        return $"KZ-{ticketId:D6}-{random}";
    }
}
