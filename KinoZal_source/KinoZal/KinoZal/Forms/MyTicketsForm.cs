using KinoZal.Models;
using KinoZal.Services;
using KinoZal.UI;

namespace KinoZal.Forms;

/// <summary>Личный кабинет зрителя: список билетов, оплата брони, возврат и печать.</summary>
public class MyTicketsForm : Form
{
    private readonly AppServices _app;
    private readonly Viewer _viewer;
    private readonly DataGridView _grid = Ui.Grid();
    private readonly Label _lblBonus = new() { AutoSize = true, ForeColor = Ui.Muted };

    public MyTicketsForm(AppServices app)
    {
        _app = app;
        _viewer = app.Auth.CurrentUser as Viewer
                  ?? throw new InvalidOperationException("Раздел доступен только зрителю.");

        Ui.ApplyFormDefaults(this, "КиноЗал — мои билеты", 940, 540);
        Controls.Add(Ui.Header("Мои билеты", _viewer.FullName + " • " + _viewer.Email));

        _grid.Location = new Point(20, 88);
        _grid.Size = new Size(900, 360);
        _grid.Columns.Add("Code", "Код билета");
        _grid.Columns.Add("Movie", "Фильм");
        _grid.Columns.Add("Start", "Сеанс");
        _grid.Columns.Add("Hall", "Зал");
        _grid.Columns.Add("Seat", "Место");
        _grid.Columns.Add("Price", "Цена");
        _grid.Columns.Add("Status", "Статус");
        _grid.Columns["Movie"]!.FillWeight = 150;
        _grid.Columns["Code"]!.FillWeight = 120;

        var btnPay = Ui.AccentButton("Оплатить бронь", 160);
        btnPay.Location = new Point(20, 465);
        btnPay.Click += (_, _) => PayBooking();

        var btnReturn = Ui.SecondaryButton("Вернуть / отменить", 170);
        btnReturn.Location = new Point(190, 465);
        btnReturn.Click += (_, _) => ReturnTicket();

        var btnPrint = Ui.SecondaryButton("Печать билета", 150);
        btnPrint.Location = new Point(370, 465);
        btnPrint.Click += (_, _) => PrintTicket();

        _lblBonus.Location = new Point(540, 474);

        var btnClose = Ui.SecondaryButton("Закрыть", 120);
        btnClose.Location = new Point(800, 465);
        btnClose.DialogResult = DialogResult.Cancel;
        CancelButton = btnClose;

        Controls.AddRange(new Control[] { _grid, btnPay, btnReturn, btnPrint, _lblBonus, btnClose });
        LoadTickets();
    }

    private void LoadTickets()
    {
        _app.Booking.ExpireOverdueBookings(DateTime.Now);
        _grid.Rows.Clear();

        foreach (var ticket in _app.Booking.GetUserTickets(_viewer.Id))
        {
            var session = _app.Store.GetSession(ticket.SessionId);
            var movie = session == null ? null : _app.Store.GetMovie(session.MovieId);
            var hall = session == null ? null : _app.Store.GetHall(session.HallId);

            int index = _grid.Rows.Add(
                ticket.Code,
                movie?.Title ?? "—",
                session?.StartTime.ToString("dd.MM.yyyy HH:mm") ?? "—",
                hall?.Name ?? "—",
                $"ряд {ticket.Row}, место {ticket.SeatNumber}",
                Ui.Money(ticket.Price),
                ticket.Status.ToRussian());

            var row = _grid.Rows[index];
            row.Tag = ticket;
            row.DefaultCellStyle.BackColor = ticket.Status switch
            {
                TicketStatus.Paid => Color.FromArgb(232, 245, 233),
                TicketStatus.Booked => Color.FromArgb(255, 248, 225),
                TicketStatus.Used => Color.FromArgb(236, 239, 241),
                _ => Color.White
            };
            if (!ticket.OccupiesSeat)
                row.DefaultCellStyle.ForeColor = Color.Gray;
        }

        _lblBonus.Text = $"Бонусных баллов: {_viewer.BonusPoints}";
    }

    private Ticket? SelectedTicket() =>
        _grid.SelectedRows.Count > 0 ? _grid.SelectedRows[0].Tag as Ticket : null;

    private void PayBooking()
    {
        var ticket = SelectedTicket();
        if (ticket == null || ticket.Status != TicketStatus.Booked)
        {
            Ui.ShowError(this, "Выберите билет в статусе «Забронирован».");
            return;
        }

        // Оплачиваем все неоплаченные места этого же сеанса одним заказом.
        var order = _app.Booking.GetUserTickets(_viewer.Id)
            .Where(t => t.SessionId == ticket.SessionId && t.Status == TicketStatus.Booked)
            .ToList();

        using (var form = new PaymentForm(_app, order))
        {
            if (form.ShowDialog(this) == DialogResult.OK)
                Ui.ShowInfo(this, "Оплата прошла успешно. Билеты действительны для входа в зал.");
        }
        LoadTickets();
    }

    private void ReturnTicket()
    {
        var ticket = SelectedTicket();
        if (ticket == null)
        {
            Ui.ShowError(this, "Выберите билет в списке.");
            return;
        }

        string question = ticket.Status == TicketStatus.Paid
            ? $"Вернуть билет {ticket.Code}? Сумма {Ui.Money(ticket.Price)} будет возвращена на карту."
            : $"Отменить бронь {ticket.Code}?";
        if (!Ui.Confirm(this, question))
            return;

        try
        {
            _app.Booking.CancelTicket(ticket);
            LoadTickets();
        }
        catch (BookingException ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }

    private void PrintTicket()
    {
        var ticket = SelectedTicket();
        if (ticket == null || ticket.Status != TicketStatus.Paid)
        {
            Ui.ShowError(this, "Печать доступна только для оплаченных билетов.");
            return;
        }
        TicketPrinter.ShowPreview(this, new List<Ticket> { ticket }, _app.Store);
    }
}
