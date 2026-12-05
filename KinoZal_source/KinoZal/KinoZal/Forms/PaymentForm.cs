using KinoZal.Models;
using KinoZal.Services;
using KinoZal.UI;

namespace KinoZal.Forms;

/// <summary>Оплата забронированных билетов банковской картой с возможностью списать бонусы.</summary>
public class PaymentForm : Form
{
    private readonly AppServices _app;
    private readonly List<Ticket> _tickets;
    private readonly decimal _total;
    private readonly int _bonusAvailable;
    private readonly DateTime _holdUntil;

    private readonly MaskedTextBox _txtCard = new() { Mask = "0000 0000 0000 0000", Width = 300 };
    private readonly MaskedTextBox _txtExpiry = new() { Mask = @"00\/00", Width = 80 };
    private readonly TextBox _txtCvv = new() { Width = 80, MaxLength = 3, UseSystemPasswordChar = true };
    private readonly CheckBox _chkBonus = new() { AutoSize = true };
    private readonly Label _lblToPay = new() { AutoSize = true, Font = Ui.HeaderFont };
    private readonly Label _lblTimer = new() { AutoSize = true, ForeColor = Ui.Accent };
    private readonly Button _btnPay = Ui.AccentButton("Оплатить", 180);
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };

    public PaymentForm(AppServices app, List<Ticket> tickets)
    {
        _app = app;
        _tickets = tickets;
        _total = tickets.Sum(t => t.Price);
        _holdUntil = tickets.Min(t => t.CreatedAt) + BookingService.BookingHoldTime;

        var session = app.Store.GetSession(tickets[0].SessionId);
        var movie = session == null ? null : app.Store.GetMovie(session.MovieId);

        Ui.ApplyFormDefaults(this, "КиноЗал — оплата", 440, 470);
        Controls.Add(Ui.Header("Оплата заказа",
            $"{movie?.Title} • {session?.StartTime:dd.MM.yyyy HH:mm}"));

        var lblSummary = new Label
        {
            AutoSize = true, Location = new Point(40, 88),
            Text = $"Билетов: {tickets.Count}, места: " +
                   string.Join(", ", tickets.Select(t => $"{t.Row}-{t.SeatNumber}")) +
                   $"\nСумма заказа: {Ui.Money(_total)}"
        };
        _lblTimer.Location = new Point(40, 132);

        Controls.Add(Ui.Caption("Номер карты", 40, 162));
        _txtCard.Location = new Point(40, 184);
        Controls.Add(Ui.Caption("Срок (ММ/ГГ)", 40, 220));
        _txtExpiry.Location = new Point(40, 242);
        Controls.Add(Ui.Caption("CVV", 160, 220));
        _txtCvv.Location = new Point(160, 242);

        if (app.Auth.CurrentUser is Viewer viewer)
            _bonusAvailable = PaymentService.MaxBonusFor(_total, viewer.BonusPoints);
        _chkBonus.Text = $"Списать бонусы: {_bonusAvailable} (1 балл = 1 ₽)";
        _chkBonus.Enabled = _bonusAvailable > 0;
        _chkBonus.Location = new Point(40, 283);
        _chkBonus.CheckedChanged += (_, _) => UpdateToPay();

        _lblToPay.Location = new Point(40, 315);

        _btnPay.Location = new Point(40, 355);
        _btnPay.Click += (_, _) => DoPay();
        var btnCancel = Ui.SecondaryButton("Оплатить позже", 180);
        btnCancel.Location = new Point(230, 355);
        btnCancel.DialogResult = DialogResult.Cancel;

        var lblTest = new Label
        {
            AutoSize = true, Location = new Point(40, 405), ForeColor = Ui.Muted, Font = Ui.SmallFont,
            Text = "Учебный режим: карта 4111 1111 1111 1111,\nсрок — любой будущий, CVV — любые 3 цифры."
        };

        Controls.AddRange(new Control[] { lblSummary, _lblTimer, _txtCard, _txtExpiry, _txtCvv, _chkBonus, _lblToPay, _btnPay, btnCancel, lblTest });
        AcceptButton = _btnPay;
        CancelButton = btnCancel;

        _timer.Tick += (_, _) => UpdateTimer();
        _timer.Start();
        FormClosed += (_, _) => _timer.Stop();

        UpdateTimer();
        UpdateToPay();
    }

    private int BonusToUse => _chkBonus.Checked ? _bonusAvailable : 0;

    private void UpdateToPay() => _lblToPay.Text = "К оплате: " + Ui.Money(_total - BonusToUse);

    private void UpdateTimer()
    {
        TimeSpan left = _holdUntil - DateTime.Now;
        if (left <= TimeSpan.Zero)
        {
            _timer.Stop();
            _lblTimer.Text = "Время брони истекло, места освобождены.";
            _btnPay.Enabled = false;
            return;
        }
        _lblTimer.Text = $"Бронь действует ещё {left:mm\\:ss}";
    }

    private void DoPay()
    {
        // Перед списанием денег убеждаемся, что бронь ещё действует.
        _app.Booking.ExpireOverdueBookings(DateTime.Now);
        if (_tickets.Any(t => t.Status != TicketStatus.Booked))
        {
            Ui.ShowError(this, "Бронь больше не действует. Выберите места заново.");
            DialogResult = DialogResult.Cancel;
            return;
        }

        decimal amount = _total - BonusToUse;
        var result = _app.Payment.Pay(_txtCard.Text, _txtExpiry.Text, _txtCvv.Text, amount);
        if (!result.Success)
        {
            Ui.ShowError(this, result.Message);
            return;
        }

        try
        {
            _app.Booking.ConfirmPayment(_tickets, _app.Auth.CurrentUser, BonusToUse);
            DialogResult = DialogResult.OK;
        }
        catch (BookingException ex)
        {
            Ui.ShowError(this, ex.Message);
            DialogResult = DialogResult.Cancel;
        }
    }
}
