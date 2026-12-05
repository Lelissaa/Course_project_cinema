using System.Text.Json.Serialization;

namespace KinoZal.Models;

/// <summary>
/// Состояния билета. Booked и Paid образуют составное состояние «Действующий»
/// (см. диаграмму состояний в пояснительной записке).
/// </summary>
public enum TicketStatus
{
    Booked,     // Забронирован
    Paid,       // Оплачен
    Used,       // Использован (погашен на входе)
    Cancelled,  // Отменён зрителем или кассиром
    Expired     // Аннулирован: бронь не оплачена вовремя
}

/// <summary>Билет на конкретное место конкретного сеанса.</summary>
public class Ticket
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public int SessionId { get; set; }
    /// <summary>Идентификатор зрителя; 0 — билет продан на кассе без регистрации.</summary>
    public int UserId { get; set; }
    public int Row { get; set; }
    public int SeatNumber { get; set; }
    public decimal Price { get; set; }
    public TicketStatus Status { get; set; } = TicketStatus.Booked;
    public DateTime CreatedAt { get; set; }
    public DateTime? PaidAt { get; set; }

    /// <summary>Составное состояние «Действующий»: забронирован или оплачен.</summary>
    [JsonIgnore]
    public bool IsActive => Status is TicketStatus.Booked or TicketStatus.Paid;

    /// <summary>Место считается занятым, пока билет действует или уже использован.</summary>
    [JsonIgnore]
    public bool OccupiesSeat => IsActive || Status == TicketStatus.Used;

    /// <summary>Событие «оплатить»: Забронирован → Оплачен.</summary>
    public void Pay(DateTime now)
    {
        if (Status != TicketStatus.Booked)
            throw new InvalidOperationException("Оплатить можно только забронированный билет.");
        Status = TicketStatus.Paid;
        PaidAt = now;
    }

    /// <summary>Событие «отменить»: из любого вложенного состояния «Действующий» → Отменён.</summary>
    public void Cancel()
    {
        if (!IsActive)
            throw new InvalidOperationException("Отменить можно только действующий билет.");
        Status = TicketStatus.Cancelled;
    }

    /// <summary>Событие по времени «истёк срок брони»: Забронирован → Аннулирован.</summary>
    public void Expire()
    {
        if (Status != TicketStatus.Booked)
            throw new InvalidOperationException("Аннулировать можно только неоплаченную бронь.");
        Status = TicketStatus.Expired;
    }

    /// <summary>Событие «предъявить на входе»: Оплачен → Использован.</summary>
    public void Use()
    {
        if (Status != TicketStatus.Paid)
            throw new InvalidOperationException("Пропустить можно только по оплаченному билету.");
        Status = TicketStatus.Used;
    }
}

public static class TicketStatusExtensions
{
    public static string ToRussian(this TicketStatus status) => status switch
    {
        TicketStatus.Booked => "Забронирован",
        TicketStatus.Paid => "Оплачен",
        TicketStatus.Used => "Использован",
        TicketStatus.Cancelled => "Отменён",
        TicketStatus.Expired => "Аннулирован",
        _ => status.ToString()
    };
}
