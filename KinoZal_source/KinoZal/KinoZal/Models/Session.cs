namespace KinoZal.Models;

/// <summary>Сеанс: показ фильма в зале в заданное время.</summary>
public class Session
{
    /// <summary>Наценка на места в VIP-рядах.</summary>
    public const decimal VipMultiplier = 1.5m;

    public int Id { get; set; }
    public int MovieId { get; set; }
    public int HallId { get; set; }
    public DateTime StartTime { get; set; }
    public decimal BasePrice { get; set; }

    public decimal GetPrice(Hall hall, int row) =>
        hall.IsVipRow(row) ? Math.Round(BasePrice * VipMultiplier) : BasePrice;

    public DateTime GetEndTime(Movie movie) => StartTime.AddMinutes(movie.DurationMinutes);

    public bool HasStarted(DateTime now) => now >= StartTime;
}
