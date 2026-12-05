using KinoZal.Models;
using KinoZal.Services;
using KinoZal.UI;

namespace KinoZal.Forms;

/// <summary>Главное окно — афиша: фильмы на выбранную дату, описание и сеансы.</summary>
public class MainForm : Form
{
    private const string AllGenres = "Все жанры";

    private readonly AppServices _app;
    private readonly DateTimePicker _dtpDate = new() { Format = DateTimePickerFormat.Short, Width = 130 };
    private readonly ComboBox _cmbGenre = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly TextBox _txtSearch = new() { Width = 170, PlaceholderText = "название фильма" };
    private readonly ListView _lvMovies = new()
    {
        View = View.Details, FullRowSelect = true, HideSelection = false, MultiSelect = false,
        Location = new Point(20, 135), Size = new Size(400, 500)
    };
    private readonly ListView _lvSessions = new()
    {
        View = View.Details, FullRowSelect = true, HideSelection = false, MultiSelect = false,
        Location = new Point(20, 200), Size = new Size(618, 230)
    };
    private readonly Label _lblTitle = new() { AutoSize = true, Location = new Point(18, 14), Font = Ui.TitleFont, ForeColor = Ui.Dark };
    private readonly Label _lblInfo = new() { AutoSize = true, Location = new Point(20, 56), ForeColor = Ui.Accent };
    private readonly Label _lblDescription = new() { AutoSize = true, Location = new Point(20, 84), MaximumSize = new Size(615, 0) };
    private readonly Label _lblSessions = new() { AutoSize = true, Location = new Point(20, 170), Font = Ui.HeaderFont };
    private readonly Button _btnChooseSeats = Ui.AccentButton("Выбрать места", 200);
    private readonly ToolStripStatusLabel _statusUser = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel _statusBonus = new();

    public MainForm(AppServices app)
    {
        _app = app;
        var user = app.Auth.CurrentUser;
        Ui.ApplyFormDefaults(this, "КиноЗал — афиша", 1120, 670);
        Controls.Add(Ui.Header("КиноЗал", "Афиша кинотеатра • " + (user == null ? "гость" : user.FullName)));

        // Строка фильтров
        Controls.Add(Ui.Caption("Дата", 20, 89));
        _dtpDate.Location = new Point(62, 85);
        _dtpDate.MinDate = DateTime.Today;
        _dtpDate.MaxDate = DateTime.Today.AddDays(30);
        _dtpDate.Value = DateTime.Today;
        Controls.Add(Ui.Caption("Жанр", 210, 89));
        _cmbGenre.Location = new Point(252, 85);
        Controls.Add(Ui.Caption("Поиск", 420, 89));
        _txtSearch.Location = new Point(468, 85);
        Controls.AddRange(new Control[] { _dtpDate, _cmbGenre, _txtSearch });

        Controls.Add(BuildRoleButtons(user));

        // Список фильмов
        _lvMovies.Columns.Add("Фильм", 215);
        _lvMovies.Columns.Add("Жанр", 105);
        _lvMovies.Columns.Add("Возраст", 70);
        _lvMovies.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
        Controls.Add(_lvMovies);

        // Карточка фильма и сеансы
        var card = new Panel
        {
            Location = new Point(440, 135), Size = new Size(660, 500),
            BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        _lvSessions.Columns.Add("Начало", 90);
        _lvSessions.Columns.Add("Зал", 210);
        _lvSessions.Columns.Add("Цена от", 110);
        _lvSessions.Columns.Add("Свободных мест", 180);
        _lvSessions.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _btnChooseSeats.Location = new Point(20, 445);
        _btnChooseSeats.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        var lblHint = new Label
        {
            AutoSize = true, Location = new Point(235, 453), ForeColor = Ui.Muted,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
            Text = user == null ? "Покупка билетов доступна после входа" : "Выберите сеанс и нажмите «Выбрать места»"
        };
        card.Controls.AddRange(new Control[] { _lblTitle, _lblInfo, _lblDescription, _lblSessions, _lvSessions, _btnChooseSeats, lblHint });
        Controls.Add(card);

        var status = new StatusStrip();
        status.Items.Add(_statusUser);
        status.Items.Add(_statusBonus);
        Controls.Add(status);

        _dtpDate.ValueChanged += (_, _) => RefreshMovies();
        _cmbGenre.SelectedIndexChanged += (_, _) => RefreshMovies();
        _txtSearch.TextChanged += (_, _) => RefreshMovies();
        _lvMovies.SelectedIndexChanged += (_, _) => ShowMovie(SelectedMovie());
        _lvSessions.DoubleClick += (_, _) => ChooseSeats();
        _btnChooseSeats.Click += (_, _) => ChooseSeats();

        // При изменении размера окна карточка фильма растягивается вместе с текстом и таблицей сеансов.
        card.Resize += (_, _) => _lblDescription.MaximumSize = new Size(Math.Max(300, card.ClientSize.Width - 45), 0);
        _lvSessions.Resize += (_, _) => FitSessionColumns();

        // Окно приложения открывается на весь экран; F11 — полноэкранный режим без рамки.
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimumSize = SizeFromClientSize(new Size(1120, 670));
        KeyPreview = true;
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.F11)
            {
                ToggleFullScreen();
                e.Handled = true;
            }
        };

        LoadGenres();
        RefreshMovies();
        UpdateStatus();
        WindowState = FormWindowState.Maximized;
    }

    /// <summary>F11: переключение между развёрнутым окном и полноэкранным режимом без рамки.</summary>
    private void ToggleFullScreen()
    {
        if (FormBorderStyle == FormBorderStyle.None)
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            WindowState = FormWindowState.Maximized;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Normal; // повторное развёртывание закрывает и панель задач
            WindowState = FormWindowState.Maximized;
        }
    }

    /// <summary>Последний столбец таблицы сеансов занимает оставшуюся ширину.</summary>
    private void FitSessionColumns()
    {
        if (_lvSessions.Columns.Count < 4) return;
        int used = _lvSessions.Columns[0].Width + _lvSessions.Columns[1].Width + _lvSessions.Columns[2].Width;
        _lvSessions.Columns[3].Width = Math.Max(120, _lvSessions.ClientSize.Width - used - 4);
    }

    private bool _logoutRequested;

    /// <summary>true — пользователь нажал «Выйти» и нужно снова показать окно входа.</summary>
    public bool LogoutRequested => _logoutRequested;

    private FlowLayoutPanel BuildRoleButtons(User? user)
    {
        var flow = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft, WrapContents = false,
            Location = new Point(680, 80), Size = new Size(425, 44),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };

        var btnLogout = Ui.SecondaryButton(user == null ? "Войти" : "Выйти", 90);
        btnLogout.Click += (_, _) =>
        {
            _logoutRequested = true;
            Close();
        };
        flow.Controls.Add(btnLogout);

        if (user is Viewer)
        {
            var btnTickets = Ui.SecondaryButton("Мои билеты", 130);
            btnTickets.Click += (_, _) => OpenMyTickets();
            flow.Controls.Add(btnTickets);
        }

        if (user is Employee employee)
        {
            var btnCheck = Ui.SecondaryButton("Контроль входа", 140);
            btnCheck.Click += (_, _) =>
            {
                using var form = new TicketCheckForm(_app);
                form.ShowDialog(this);
            };
            flow.Controls.Add(btnCheck);

            if (employee.IsAdmin)
            {
                var btnAdmin = Ui.AccentButton("Администрирование", 170);
                btnAdmin.Click += (_, _) => OpenAdmin();
                flow.Controls.Add(btnAdmin);
            }
        }
        return flow;
    }

    private void LoadGenres()
    {
        string? current = _cmbGenre.SelectedItem as string;
        _cmbGenre.Items.Clear();
        _cmbGenre.Items.Add(AllGenres);
        foreach (string genre in _app.Catalog.GetGenres())
            _cmbGenre.Items.Add(genre);
        int index = current == null ? 0 : _cmbGenre.Items.IndexOf(current);
        _cmbGenre.SelectedIndex = index < 0 ? 0 : index;
    }

    private void RefreshMovies()
    {
        string genre = _cmbGenre.SelectedItem as string ?? AllGenres;
        string query = _txtSearch.Text.Trim();
        DateTime date = _dtpDate.Value.Date;
        DateTime now = DateTime.Now;
        var data = _app.Store.Data;

        var movies = data.Movies
            .Where(m => genre == AllGenres || m.Genre == genre)
            .Where(m => query.Length == 0 || m.Title.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Where(m => data.Sessions.Any(s => s.MovieId == m.Id && s.StartTime.Date == date && s.StartTime > now))
            .OrderBy(m => m.Title)
            .ToList();

        _lvMovies.BeginUpdate();
        _lvMovies.Items.Clear();
        foreach (var movie in movies)
            _lvMovies.Items.Add(new ListViewItem(new[] { movie.Title, movie.Genre, movie.AgeRating }) { Tag = movie });
        _lvMovies.EndUpdate();

        if (_lvMovies.Items.Count > 0)
            _lvMovies.Items[0].Selected = true;
        else
            ShowMovie(null);
    }

    private Movie? SelectedMovie() =>
        _lvMovies.SelectedItems.Count > 0 ? _lvMovies.SelectedItems[0].Tag as Movie : null;

    private void ShowMovie(Movie? movie)
    {
        _lvSessions.Items.Clear();
        if (movie == null)
        {
            _lblTitle.Text = "Нет сеансов";
            _lblInfo.Text = "";
            _lblDescription.Text = "На выбранную дату по заданным условиям сеансов не найдено.";
            _lblSessions.Text = "";
            _btnChooseSeats.Enabled = false;
            return;
        }

        _lblTitle.Text = movie.Title;
        _lblInfo.Text = $"{movie.Genre} • {movie.DurationText} • {movie.AgeRating} • {movie.Director}, {movie.Year}";
        _lblDescription.Text = movie.Description;
        DateTime date = _dtpDate.Value.Date;
        _lblSessions.Text = $"Сеансы на {date:dd.MM.yyyy}";

        var sessions = _app.Store.Data.Sessions
            .Where(s => s.MovieId == movie.Id && s.StartTime.Date == date && s.StartTime > DateTime.Now)
            .OrderBy(s => s.StartTime);

        foreach (var session in sessions)
        {
            var hall = _app.Store.GetHall(session.HallId);
            if (hall == null) continue;
            int free = _app.Booking.GetFreeSeatsCount(session);
            var item = new ListViewItem(new[]
            {
                session.StartTime.ToString("HH:mm"), hall.Name, Ui.Money(session.BasePrice), $"{free} из {hall.Capacity}"
            }) { Tag = session };
            if (free == 0) item.ForeColor = Color.Gray;
            _lvSessions.Items.Add(item);
        }

        if (_lvSessions.Items.Count > 0)
            _lvSessions.Items[0].Selected = true;
        _btnChooseSeats.Enabled = _lvSessions.Items.Count > 0;
    }

    private void ChooseSeats()
    {
        if (_lvSessions.SelectedItems.Count == 0 || _lvSessions.SelectedItems[0].Tag is not Session session)
        {
            Ui.ShowError(this, "Выберите сеанс в списке.");
            return;
        }
        if (_app.Auth.IsGuest)
        {
            Ui.ShowInfo(this, "Покупка билетов доступна после входа или регистрации.\nНажмите «Войти».");
            return;
        }

        using (var form = new SeatSelectionForm(_app, session))
            form.ShowDialog(this);

        ShowMovie(SelectedMovie());
        UpdateStatus();
    }

    private void OpenMyTickets()
    {
        using (var form = new MyTicketsForm(_app))
            form.ShowDialog(this);
        ShowMovie(SelectedMovie());
        UpdateStatus();
    }

    private void OpenAdmin()
    {
        using (var form = new AdminForm(_app))
            form.ShowDialog(this);
        LoadGenres();
        RefreshMovies();
    }

    private void UpdateStatus()
    {
        var user = _app.Auth.CurrentUser;
        _statusUser.Text = user == null
            ? "Вы вошли как гость"
            : $"Пользователь: {user.FullName} ({user.RoleName})";
        _statusBonus.Text = user is Viewer viewer ? $"Бонусных баллов: {viewer.BonusPoints}" : "";
    }
}
