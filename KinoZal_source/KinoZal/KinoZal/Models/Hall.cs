using System.Text.Json.Serialization;

namespace KinoZal.Models;

/// <summary>Кинозал: прямоугольная схема рядов и мест, часть рядов может быть VIP.</summary>
public class Hall
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Rows { get; set; }
    public int SeatsPerRow { get; set; }
    public List<int> VipRows { get; set; } = new();

    [JsonIgnore]
    public int Capacity => Rows * SeatsPerRow;

    public bool IsVipRow(int row) => VipRows.Contains(row);

    public bool HasSeat(int row, int seat) =>
        row >= 1 && row <= Rows && seat >= 1 && seat <= SeatsPerRow;

    public override string ToString() => Name;
}
