using System.Drawing.Printing;
using KinoZal.Data;
using KinoZal.Models;

namespace KinoZal.UI;

/// <summary>Печать билетов: по одному билету на страницу, с предварительным просмотром.</summary>
public static class TicketPrinter
{
    public static void ShowPreview(IWin32Window owner, IReadOnlyList<Ticket> tickets, DataStore store)
    {
        if (tickets.Count == 0) return;

        int index = 0;
        using var document = new PrintDocument { DocumentName = "Билеты КиноЗал" };
        document.BeginPrint += (_, _) => index = 0;
        document.PrintPage += (_, e) =>
        {
            if (e.Graphics == null) return;
            DrawTicket(e.Graphics, e.MarginBounds, tickets[index], store);
            index++;
            e.HasMorePages = index < tickets.Count;
        };

        using var preview = new PrintPreviewDialog
        {
            Document = document,
            Width = 900,
            Height = 650,
            Text = "Предварительный просмотр билета"
        };
        preview.ShowDialog(owner);
    }

    private static void DrawTicket(Graphics g, Rectangle bounds, Ticket ticket, DataStore store)
    {
        var session = store.GetSession(ticket.SessionId);
        var movie = session == null ? null : store.GetMovie(session.MovieId);
        var hall = session == null ? null : store.GetHall(session.HallId);

        var rect = new Rectangle(bounds.Left, bounds.Top, Math.Min(bounds.Width, 640), 300);
        using var border = new Pen(Color.Black, 2);
        using var titleFont = new Font("Segoe UI", 20, FontStyle.Bold);
        using var bigFont = new Font("Segoe UI", 16, FontStyle.Bold);
        using var textFont = new Font("Segoe UI", 12);
        using var codeFont = new Font("Consolas", 18, FontStyle.Bold);
        using var accent = new SolidBrush(Ui.Accent);

        g.DrawRectangle(border, rect);
        g.FillRectangle(accent, rect.Left, rect.Top, rect.Width, 50);
        g.DrawString("КИНОТЕАТР «КИНОЗАЛ» — БИЛЕТ", titleFont, Brushes.White, rect.Left + 15, rect.Top + 8);

        int y = rect.Top + 65;
        g.DrawString($"{movie?.Title} ({movie?.AgeRating})", bigFont, Brushes.Black, rect.Left + 15, y);
        y += 40;
        g.DrawString($"Сеанс: {session?.StartTime:dd.MM.yyyy HH:mm}", textFont, Brushes.Black, rect.Left + 15, y);
        y += 28;
        g.DrawString($"Зал: {hall?.Name}", textFont, Brushes.Black, rect.Left + 15, y);
        y += 28;
        g.DrawString($"Ряд {ticket.Row}, место {ticket.SeatNumber}", bigFont, Brushes.Black, rect.Left + 15, y);
        y += 40;
        g.DrawString($"Цена: {Ui.Money(ticket.Price)}   Оплачен: {ticket.PaidAt:dd.MM.yyyy HH:mm}", textFont, Brushes.Black, rect.Left + 15, y);

        // Штрихкод Code 39 считывается сканером на входе (сканер работает как клавиатура).
        DrawCode39(g, ticket.Code, rect.Right - 300, rect.Top + 150, 55, 1.2f);
        g.DrawString(ticket.Code, codeFont, Brushes.Black, rect.Right - 300, rect.Top + 212);
    }

    /// <summary>Таблица Code 39: 9 элементов (полоса/пробел), 1 — широкий, 0 — узкий.</summary>
    private static readonly Dictionary<char, string> Code39 = new()
    {
        ['0'] = "000110100", ['1'] = "100100001", ['2'] = "001100001", ['3'] = "101100000",
        ['4'] = "000110001", ['5'] = "100110000", ['6'] = "001110000", ['7'] = "000100101",
        ['8'] = "100100100", ['9'] = "001100100", ['A'] = "100001001", ['B'] = "001001001",
        ['C'] = "101001000", ['D'] = "000011001", ['E'] = "100011000", ['F'] = "001011000",
        ['G'] = "000001101", ['H'] = "100001100", ['I'] = "001001100", ['J'] = "000011100",
        ['K'] = "100000011", ['L'] = "001000011", ['M'] = "101000010", ['N'] = "000010011",
        ['O'] = "100010010", ['P'] = "001010010", ['Q'] = "000000111", ['R'] = "100000110",
        ['S'] = "001000110", ['T'] = "000010110", ['U'] = "110000001", ['V'] = "011000001",
        ['W'] = "111000000", ['X'] = "010010001", ['Y'] = "110010000", ['Z'] = "011010000",
        ['-'] = "010000101", ['*'] = "010010100"
    };

    private static void DrawCode39(Graphics g, string text, float x, float y, float height, float narrow)
    {
        float wide = narrow * 2.5f;
        string data = "*" + text.ToUpperInvariant() + "*";
        foreach (char c in data)
        {
            if (!Code39.TryGetValue(c, out string? pattern))
                continue;
            for (int i = 0; i < pattern.Length; i++)
            {
                float width = pattern[i] == '1' ? wide : narrow;
                if (i % 2 == 0)
                    g.FillRectangle(Brushes.Black, x, y, width, height);
                x += width;
            }
            x += narrow; // промежуток между символами
        }
    }
}
