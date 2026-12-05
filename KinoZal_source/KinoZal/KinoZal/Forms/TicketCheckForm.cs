using KinoZal.Models;
using KinoZal.Services;
using KinoZal.UI;

namespace KinoZal.Forms;

/// <summary>Контроль на входе в зал: поиск билета по коду и погашение.</summary>
public class TicketCheckForm : Form
{
    private readonly AppServices _app;
    private readonly TextBox _txtCode = new() { Width = 300, CharacterCasing = CharacterCasing.Upper };
    private readonly Label _lblInfo = new() { AutoSize = true, Location = new Point(14, 12), MaximumSize = new Size(420, 0) };
    private readonly Label _lblVerdict = new() { AutoSize = true, Font = Ui.HeaderFont };
    private readonly Button _btnPass = Ui.AccentButton("Пропустить в зал", 220);
    private Ticket? _ticket;

    public TicketCheckForm(AppServices app)
    {
        _app = app;
        Ui.ApplyFormDefaults(this, "КиноЗал — контроль входа", 520, 430);
        Controls.Add(Ui.Header("Контроль входа", "Отсканируйте или введите код билета"));

        Controls.Add(Ui.Caption("Код билета", 30, 92));
        _txtCode.Location = new Point(30, 115);

        var btnFind = Ui.SecondaryButton("Найти", 140);
        btnFind.Location = new Point(345, 111);
        btnFind.Click += (_, _) => FindTicket();

        var infoPanel = new Panel
        {
            Location = new Point(30, 160), Size = new Size(455, 150),
            BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle
        };
        infoPanel.Controls.Add(_lblInfo);

        _lblVerdict.Location = new Point(30, 318);

        _btnPass.Location = new Point(30, 360);
        _btnPass.Enabled = false;
        _btnPass.Click += (_, _) => PassTicket();

        var btnClose = Ui.SecondaryButton("Закрыть", 140);
        btnClose.Location = new Point(345, 360);
        btnClose.DialogResult = DialogResult.Cancel;
        CancelButton = btnClose;

        Controls.AddRange(new Control[] { _txtCode, btnFind, infoPanel, _lblVerdict, _btnPass, btnClose });
        AcceptButton = btnFind;
    }

    private void FindTicket()
    {
        _ticket = _app.Booking.FindByCode(_txtCode.Text);
        _btnPass.Enabled = false;

        if (_ticket == null)
        {
            _lblInfo.Text = "Билет с таким кодом не найден.";
            ShowVerdict(false, "Проход запрещён");
            return;
        }

        var session = _app.Store.GetSession(_ticket.SessionId);
        var movie = session == null ? null : _app.Store.GetMovie(session.MovieId);
        var hall = session == null ? null : _app.Store.GetHall(session.HallId);
        _lblInfo.Text =
            $"Фильм: {movie?.Title} ({movie?.AgeRating})\n" +
            $"Сеанс: {session?.StartTime:dd.MM.yyyy HH:mm}, {hall?.Name}\n" +
            $"Место: ряд {_ticket.Row}, место {_ticket.SeatNumber}\n" +
            $"Статус: {_ticket.Status.ToRussian()}";

        string? reason = _app.Booking.CheckEntry(_ticket, DateTime.Now);
        if (reason == null)
        {
            ShowVerdict(true, "Проход разрешён");
            _btnPass.Enabled = true;
        }
        else
        {
            ShowVerdict(false, reason);
        }
    }

    private void PassTicket()
    {
        if (_ticket == null) return;
        try
        {
            _app.Booking.UseTicket(_ticket);
            ShowVerdict(true, "Билет погашен. Приятного просмотра!");
            _btnPass.Enabled = false;
            _txtCode.Clear();
            _txtCode.Focus();
        }
        catch (BookingException ex)
        {
            ShowVerdict(false, ex.Message);
        }
    }

    private void ShowVerdict(bool ok, string text)
    {
        _lblVerdict.Text = text;
        _lblVerdict.ForeColor = ok ? Color.FromArgb(46, 125, 50) : Ui.Accent;
    }
}
