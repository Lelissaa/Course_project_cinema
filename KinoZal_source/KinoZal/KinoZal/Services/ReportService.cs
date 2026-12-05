using System.Text;
using KinoZal.Data;
using KinoZal.Models;

namespace KinoZal.Services;

public record SalesReportRow(string MovieTitle, int Sessions, int TicketsSold, decimal Revenue, double Occupancy);

/// <summary>Отчёт о продажах за период для администратора.</summary>
public class ReportService
{
    private readonly DataStore _store;

    public ReportService(DataStore store)
    {
        _store = store;
    }

    public List<SalesReportRow> GetSalesReport(DateTime from, DateTime to)
    {
        var sessions = _store.Data.Sessions
            .Where(s => s.StartTime.Date >= from.Date && s.StartTime.Date <= to.Date)
            .ToList();

        var soldTickets = _store.Data.Tickets
            .Where(t => t.Status is TicketStatus.Paid or TicketStatus.Used)
            .ToList();

        var rows = new List<SalesReportRow>();
        foreach (var group in sessions.GroupBy(s => s.MovieId))
        {
            var sessionIds = group.Select(s => s.Id).ToHashSet();
            var tickets = soldTickets.Where(t => sessionIds.Contains(t.SessionId)).ToList();
            int capacity = group.Sum(s => _store.GetHall(s.HallId)?.Capacity ?? 0);
            double occupancy = capacity == 0 ? 0 : 100.0 * tickets.Count / capacity;
            string title = _store.GetMovie(group.Key)?.Title ?? "(фильм удалён)";
            rows.Add(new SalesReportRow(title, group.Count(), tickets.Count, tickets.Sum(t => t.Price), occupancy));
        }

        return rows.OrderByDescending(r => r.Revenue).ToList();
    }

    public void ExportCsv(IEnumerable<SalesReportRow> rows, string path)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Фильм;Сеансов;Продано билетов;Выручка, руб.;Заполняемость, %");
        foreach (var r in rows)
            sb.AppendLine($"{r.MovieTitle};{r.Sessions};{r.TicketsSold};{r.Revenue:0.00};{r.Occupancy:0.0}");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }
}
