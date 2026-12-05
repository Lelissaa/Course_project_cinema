using KinoZal.Models;
using KinoZal.Services;
using KinoZal.UI;

namespace KinoZal.Forms;

/// <summary>
/// Схема зала: зритель выбирает места и бронирует их, кассир — продаёт на кассе.
/// </summary>
public class SeatSelectionForm : Form
{
    private const int SeatWidth = 36;
    private const int SeatHeight = 30;
    private const int Gap = 6;
    private const int GridLeft = 90;
    private const int GridTop = 140;

    private readonly AppServices _app;
    private readonly Session _session;
    private readonly Hall _hall;
    private readonly Movie _movie;
    private readonly bool _isCashier;
    private readonly Dictionary<(int Row, int Seat), Button> _seatButtons = new();
    private readonly HashSet<(int Row, int Seat)> _selected = new();
    private HashSet<(int Row, int Seat)> _occupied = new();
    private readonly ListBox _lstSelected = new() { Width = 240, Height = 190, IntegralHeight = false };
    private readonly Label _lblTotal = new() { AutoSize = true, Font = Ui.HeaderFont };

    public SeatSelectionForm(AppServices app, Session session)
    {
        _app = app;
        _session = session;
        _hall = app.Store.GetHall(session.HallId) ?? throw new InvalidOperationException("Зал сеанса не найден.");
        _movie = app.Store.GetMovie(session.MovieId) ?? throw new InvalidOperationException("Фильм сеанса не найден.");
        _isCashier = app.Auth.CurrentUser is Employee;

        int gridWidth = _hall.SeatsPerRow * (SeatWidth + Gap) - Gap;
        int gridHeight = _hall.Rows * (SeatHeight + Gap) - Gap;
        int sideLeft = GridLeft + gridWidth + 40;
        Ui.ApplyFormDefaults(this, "КиноЗал — выбор мест", sideLeft + 270, Math.Max(GridTop + gridHeight + 90, 540));
        Controls.Add(Ui.Header(_movie.Title,
            $"{_session.StartTime:dd.MM.yyyy HH:mm} • {_hall.Name} • {_movie.AgeRating}" +
            (_isCashier ? " • режим кассы" : "")));

        Controls.Add(new Label
        {
            Text = "Э К Р А Н", TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.FromArgb(222, 222, 234), ForeColor = Ui.Muted,
            Location = new Point(GridLeft, 92), Size = new Size(gridWidth, 26)
        });

        BuildSeatGrid();
        BuildLegend(GridTop + gridHeight + 25);
        BuildSidePanel(sideLeft);

        ReloadOccupied();
    }

    private void BuildSeatGrid()
    {
        for (int row = 1; row <= _hall.Rows; row++)
        {
            int y = GridTop + (row - 1) * (SeatHeight + Gap);
            Controls.Add(new Label { Text = $"Ряд {row}", AutoSize = true, Location = new Point(25, y + 6), ForeColor = Ui.Muted });

            for (int seat = 1; seat <= _hall.SeatsPerRow; seat++)
            {
                var key = (Row: row, Seat: seat);
                var button = new Button
                {
                    Text = seat.ToString(),
                    Size = new Size(SeatWidth, SeatHeight),
                    Location = new Point(GridLeft + (seat - 1) * (SeatWidth + Gap), y),
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.White,
                    Font = Ui.SmallFont,
                    Cursor = Cursors.Hand
                };
                button.FlatAppearance.BorderSize = 0;
                button.Click += (_, _) => ToggleSeat(key);
                _seatButtons[key] = button;
                Controls.Add(button);
            }
        }
    }

    private void BuildLegend(int y)
    {
        var items = new (Color Color, string Text)[]
        {
            (Ui.SeatFree, "Свободно"),
            (Ui.SeatVip, "VIP (+50%)"),
            (Ui.SeatTaken, "Занято"),
            (Ui.SeatSelected, "Выбрано")
        };
        int x = GridLeft;
        foreach (var item in items)
        {
            Controls.Add(new Panel { BackColor = item.Color, Location = new Point(x, y + 2), Size = new Size(16, 16) });
            Controls.Add(new Label { Text = item.Text, AutoSize = true, Location = new Point(x + 20, y), ForeColor = Ui.Muted });
            x += 120;
        }
    }

    private void BuildSidePanel(int left)
    {
        Controls.Add(Ui.Caption("Выбранные места", left, 92));
        _lstSelected.Location = new Point(left, 115);
        _lblTotal.Location = new Point(left, 318);
        var lblHint = new Label
        {
            AutoSize = true, MaximumSize = new Size(240, 0), Location = new Point(left, 350),
            ForeColor = Ui.Muted, Font = Ui.SmallFont,
            Text = _isCashier
                ? "Оплата принимается на кассе, билеты сразу получают статус «Оплачен»."
                : $"Не более {BookingService.MaxSeatsPerOrder} мест в заказе. Бронь держится {BookingService.BookingHoldTime.TotalMinutes:0} минут."
        };

        var btnConfirm = Ui.AccentButton(_isCashier ? "Продать на кассе" : "Забронировать и оплатить", 240);
        btnConfirm.Location = new Point(left, 410);
        btnConfirm.Click += (_, _) => Confirm();

        var btnClose = Ui.SecondaryButton("Закрыть", 240);
        btnClose.Location = new Point(left, 454);
        btnClose.DialogResult = DialogResult.Cancel;
        CancelButton = btnClose;

        Controls.AddRange(new Control[] { _lstSelected, _lblTotal, lblHint, btnConfirm, btnClose });
    }

    private void ReloadOccupied()
    {
        _occupied = _app.Booking.GetOccupiedSeats(_session.Id);
        _selected.RemoveWhere(s => _occupied.Contains(s));
        PaintSeats();
    }

    private void ToggleSeat((int Row, int Seat) key)
    {
        if (_occupied.Contains(key)) return;

        if (_selected.Contains(key))
            _selected.Remove(key);
        else if (_selected.Count >= BookingService.MaxSeatsPerOrder)
            Ui.ShowError(this, $"В одном заказе можно выбрать не более {BookingService.MaxSeatsPerOrder} мест.");
        else
            _selected.Add(key);

        PaintSeats();
    }

    private void PaintSeats()
    {
        foreach (var pair in _seatButtons)
        {
            var key = pair.Key;
            var button = pair.Value;
            if (_occupied.Contains(key))
            {
                button.BackColor = Ui.SeatTaken;
                button.Enabled = false;
            }
            else
            {
                button.Enabled = true;
                button.BackColor = _selected.Contains(key) ? Ui.SeatSelected
                    : _hall.IsVipRow(key.Row) ? Ui.SeatVip
                    : Ui.SeatFree;
            }
        }

        _lstSelected.Items.Clear();
        decimal total = 0;
        foreach (var seat in _selected.OrderBy(s => s.Row).ThenBy(s => s.Seat))
        {
            decimal price = _session.GetPrice(_hall, seat.Row);
            total += price;
            _lstSelected.Items.Add($"Ряд {seat.Row}, место {seat.Seat} — {Ui.Money(price)}");
        }
        _lblTotal.Text = "Итого: " + Ui.Money(total);
    }

    private void Confirm()
    {
        if (_selected.Count == 0)
        {
            Ui.ShowError(this, "Выберите хотя бы одно место на схеме зала.");
            return;
        }

        var seats = _selected.ToList();
        try
        {
            if (_isCashier)
                SellAtCashDesk(seats);
            else
                BookAndPay(seats);
        }
        catch (BookingException ex)
        {
            Ui.ShowError(this, ex.Message);
            ReloadOccupied();
        }
    }

    private void SellAtCashDesk(List<(int Row, int Seat)> seats)
    {
        decimal total = seats.Sum(s => _session.GetPrice(_hall, s.Row));
        if (!Ui.Confirm(this, $"Принять оплату {Ui.Money(total)} и выдать билеты ({seats.Count} шт.)?"))
            return;

        var tickets = _app.Booking.SellAtCashDesk(_session, seats);
        if (Ui.Confirm(this, "Билеты проданы. Напечатать билеты?"))
            TicketPrinter.ShowPreview(this, tickets, _app.Store);
        DialogResult = DialogResult.OK;
    }

    private void BookAndPay(List<(int Row, int Seat)> seats)
    {
        var tickets = _app.Booking.BookSeats(_app.Auth.CurrentUser, _session, seats);

        using var payment = new PaymentForm(_app, tickets);
        if (payment.ShowDialog(this) == DialogResult.OK)
        {
            Ui.ShowInfo(this, "Билеты оплачены!\n\nКоды билетов:\n" +
                              string.Join("\n", tickets.Select(t => $"{t.Code} — ряд {t.Row}, место {t.SeatNumber}")) +
                              "\n\nБилеты доступны в разделе «Мои билеты».");
        }
        else if (tickets.All(t => t.Status == TicketStatus.Booked))
        {
            DateTime until = tickets[0].CreatedAt + BookingService.BookingHoldTime;
            Ui.ShowInfo(this, $"Места забронированы до {until:HH:mm}.\nОплатить бронь можно в разделе «Мои билеты».");
        }
        DialogResult = DialogResult.OK;
    }
}
