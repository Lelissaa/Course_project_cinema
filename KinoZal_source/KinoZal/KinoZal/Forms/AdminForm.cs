using KinoZal.Models;
using KinoZal.Services;
using KinoZal.UI;

namespace KinoZal.Forms;

/// <summary>Администрирование: репертуар, расписание сеансов и отчёт о продажах.</summary>
public class AdminForm : Form
{
    private readonly AppServices _app;

    private readonly DataGridView _gridMovies = Ui.Grid();

    private readonly DateTimePicker _dtpSessionsDate = new() { Format = DateTimePickerFormat.Short, Width = 130 };
    private readonly DataGridView _gridSessions = Ui.Grid();
    private readonly ComboBox _cmbMovie = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 250 };
    private readonly ComboBox _cmbHall = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
    private readonly DateTimePicker _dtpStart = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy HH:mm", Width = 160 };
    private readonly NumericUpDown _numPrice = new() { Minimum = 50, Maximum = 5000, Increment = 50, Value = 350, Width = 90 };

    private readonly DateTimePicker _dtpFrom = new() { Format = DateTimePickerFormat.Short, Width = 130 };
    private readonly DateTimePicker _dtpTo = new() { Format = DateTimePickerFormat.Short, Width = 130 };
    private readonly DataGridView _gridReport = Ui.Grid();
    private readonly Label _lblReportTotal = new() { AutoSize = true, Font = Ui.HeaderFont };
    private List<SalesReportRow> _report = new();

    public AdminForm(AppServices app)
    {
        _app = app;
        Ui.ApplyFormDefaults(this, "КиноЗал — администрирование", 1000, 640);
        Controls.Add(Ui.Header("Администрирование", "Репертуар, расписание сеансов и отчёты"));

        var tabs = new TabControl { Location = new Point(15, 82), Size = new Size(970, 545) };
        tabs.TabPages.Add(BuildMoviesTab());
        tabs.TabPages.Add(BuildSessionsTab());
        tabs.TabPages.Add(BuildReportTab());
        Controls.Add(tabs);

        LoadMovies();
        LoadSessions();
        BuildReport();
    }

    // ---------- Фильмы ----------

    private TabPage BuildMoviesTab()
    {
        var page = new TabPage("Фильмы") { BackColor = Ui.Back };
        _gridMovies.Location = new Point(10, 10);
        _gridMovies.Size = new Size(940, 445);
        _gridMovies.Columns.Add("Title", "Название");
        _gridMovies.Columns.Add("Genre", "Жанр");
        _gridMovies.Columns.Add("Duration", "Длительность");
        _gridMovies.Columns.Add("Age", "Возраст");
        _gridMovies.Columns.Add("Director", "Режиссёр");
        _gridMovies.Columns.Add("Year", "Год");
        _gridMovies.Columns["Title"]!.FillWeight = 160;
        _gridMovies.CellDoubleClick += (_, _) => EditMovie();

        var btnAdd = Ui.AccentButton("Добавить фильм", 160);
        btnAdd.Location = new Point(10, 468);
        btnAdd.Click += (_, _) => AddMovie();
        var btnEdit = Ui.SecondaryButton("Изменить", 140);
        btnEdit.Location = new Point(180, 468);
        btnEdit.Click += (_, _) => EditMovie();
        var btnDelete = Ui.SecondaryButton("Удалить", 140);
        btnDelete.Location = new Point(330, 468);
        btnDelete.Click += (_, _) => DeleteMovie();

        page.Controls.AddRange(new Control[] { _gridMovies, btnAdd, btnEdit, btnDelete });
        return page;
    }

    private void LoadMovies()
    {
        _gridMovies.Rows.Clear();
        foreach (var movie in _app.Store.Data.Movies.OrderBy(m => m.Title))
        {
            int i = _gridMovies.Rows.Add(movie.Title, movie.Genre, movie.DurationText, movie.AgeRating, movie.Director, movie.Year);
            _gridMovies.Rows[i].Tag = movie;
        }

        _cmbMovie.Items.Clear();
        foreach (var movie in _app.Store.Data.Movies.OrderBy(m => m.Title))
            _cmbMovie.Items.Add(movie);
        if (_cmbMovie.Items.Count > 0) _cmbMovie.SelectedIndex = 0;
    }

    private Movie? SelectedMovie() =>
        _gridMovies.SelectedRows.Count > 0 ? _gridMovies.SelectedRows[0].Tag as Movie : null;

    private void AddMovie()
    {
        using var form = new MovieEditForm(_app, null);
        if (form.ShowDialog(this) == DialogResult.OK)
            LoadMovies();
    }

    private void EditMovie()
    {
        var movie = SelectedMovie();
        if (movie == null) return;
        using var form = new MovieEditForm(_app, movie);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            LoadMovies();
            LoadSessions();
        }
    }

    private void DeleteMovie()
    {
        var movie = SelectedMovie();
        if (movie == null || !Ui.Confirm(this, $"Удалить фильм «{movie.Title}»?")) return;
        try
        {
            _app.Catalog.DeleteMovie(movie);
            LoadMovies();
        }
        catch (CatalogException ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }

    // ---------- Сеансы ----------

    private TabPage BuildSessionsTab()
    {
        var page = new TabPage("Сеансы") { BackColor = Ui.Back };

        page.Controls.Add(Ui.Caption("Расписание на дату", 10, 16));
        _dtpSessionsDate.Location = new Point(150, 12);
        _dtpSessionsDate.ValueChanged += (_, _) => LoadSessions();

        var btnDelete = Ui.SecondaryButton("Удалить сеанс", 150);
        btnDelete.Location = new Point(800, 8);
        btnDelete.Click += (_, _) => DeleteSession();

        _gridSessions.Location = new Point(10, 48);
        _gridSessions.Size = new Size(940, 300);
        _gridSessions.Columns.Add("Start", "Начало");
        _gridSessions.Columns.Add("Movie", "Фильм");
        _gridSessions.Columns.Add("Hall", "Зал");
        _gridSessions.Columns.Add("Price", "Базовая цена");
        _gridSessions.Columns.Add("Sold", "Занято мест");
        _gridSessions.Columns["Movie"]!.FillWeight = 160;

        var group = new GroupBox { Text = "Новый сеанс", Location = new Point(10, 360), Size = new Size(940, 140) };
        group.Controls.Add(Ui.Caption("Фильм", 15, 30));
        _cmbMovie.Location = new Point(15, 52);
        group.Controls.Add(Ui.Caption("Зал", 280, 30));
        _cmbHall.Location = new Point(280, 52);
        group.Controls.Add(Ui.Caption("Дата и время начала", 485, 30));
        _dtpStart.Location = new Point(485, 52);
        _dtpStart.Value = DateTime.Today.AddDays(1).AddHours(19);
        group.Controls.Add(Ui.Caption("Цена, ₽", 660, 30));
        _numPrice.Location = new Point(660, 52);
        var btnAdd = Ui.AccentButton("Добавить", 150);
        btnAdd.Location = new Point(770, 48);
        btnAdd.Click += (_, _) => AddSession();
        var lblRule = new Label
        {
            AutoSize = true, Location = new Point(15, 95), ForeColor = Ui.Muted, Font = Ui.SmallFont,
            Text = $"Сеансы в одном зале не должны пересекаться; между сеансами — {CatalogService.CleaningBreak.TotalMinutes:0} минут на уборку."
        };
        group.Controls.AddRange(new Control[] { _cmbMovie, _cmbHall, _dtpStart, _numPrice, btnAdd, lblRule });

        foreach (var hall in _app.Store.Data.Halls)
            _cmbHall.Items.Add(hall);
        if (_cmbHall.Items.Count > 0) _cmbHall.SelectedIndex = 0;

        page.Controls.AddRange(new Control[] { _dtpSessionsDate, btnDelete, _gridSessions, group });
        return page;
    }

    private void LoadSessions()
    {
        DateTime date = _dtpSessionsDate.Value.Date;
        _gridSessions.Rows.Clear();
        var sessions = _app.Store.Data.Sessions
            .Where(s => s.StartTime.Date == date)
            .OrderBy(s => s.StartTime)
            .ThenBy(s => s.HallId);

        foreach (var session in sessions)
        {
            var movie = _app.Store.GetMovie(session.MovieId);
            var hall = _app.Store.GetHall(session.HallId);
            int capacity = hall?.Capacity ?? 0;
            int occupied = capacity - _app.Booking.GetFreeSeatsCount(session);
            int i = _gridSessions.Rows.Add(
                session.StartTime.ToString("HH:mm"),
                movie?.Title ?? "(удалён)",
                hall?.Name ?? "—",
                Ui.Money(session.BasePrice),
                $"{occupied} из {capacity}");
            _gridSessions.Rows[i].Tag = session;
        }
    }

    private void AddSession()
    {
        if (_cmbMovie.SelectedItem is not Movie movie || _cmbHall.SelectedItem is not Hall hall)
        {
            Ui.ShowError(this, "Выберите фильм и зал.");
            return;
        }
        try
        {
            var session = _app.Catalog.AddSession(movie.Id, hall.Id, _dtpStart.Value, _numPrice.Value);
            _dtpSessionsDate.Value = session.StartTime.Date;
            LoadSessions();
            Ui.ShowInfo(this, $"Сеанс «{movie.Title}» добавлен на {session.StartTime:dd.MM.yyyy HH:mm}.");
        }
        catch (CatalogException ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }

    private void DeleteSession()
    {
        if (_gridSessions.SelectedRows.Count == 0 || _gridSessions.SelectedRows[0].Tag is not Session session)
            return;
        if (!Ui.Confirm(this, $"Удалить сеанс {session.StartTime:dd.MM.yyyy HH:mm}?")) return;
        try
        {
            _app.Catalog.DeleteSession(session);
            LoadSessions();
        }
        catch (CatalogException ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }

    // ---------- Отчёт ----------

    private TabPage BuildReportTab()
    {
        var page = new TabPage("Отчёт о продажах") { BackColor = Ui.Back };

        page.Controls.Add(Ui.Caption("Период с", 10, 16));
        _dtpFrom.Location = new Point(80, 12);
        _dtpFrom.Value = DateTime.Today.AddDays(-7);
        page.Controls.Add(Ui.Caption("по", 222, 16));
        _dtpTo.Location = new Point(250, 12);
        _dtpTo.Value = DateTime.Today.AddDays(7);

        var btnBuild = Ui.AccentButton("Сформировать", 150);
        btnBuild.Location = new Point(400, 8);
        btnBuild.Click += (_, _) => BuildReport();
        var btnExport = Ui.SecondaryButton("Экспорт в CSV", 150);
        btnExport.Location = new Point(560, 8);
        btnExport.Click += (_, _) => ExportReport();

        _gridReport.Location = new Point(10, 50);
        _gridReport.Size = new Size(940, 400);
        _gridReport.Columns.Add("Movie", "Фильм");
        _gridReport.Columns.Add("Sessions", "Сеансов");
        _gridReport.Columns.Add("Tickets", "Продано билетов");
        _gridReport.Columns.Add("Revenue", "Выручка");
        _gridReport.Columns.Add("Occupancy", "Заполняемость");
        _gridReport.Columns["Movie"]!.FillWeight = 170;

        _lblReportTotal.Location = new Point(10, 465);

        page.Controls.AddRange(new Control[] { _dtpFrom, _dtpTo, btnBuild, btnExport, _gridReport, _lblReportTotal });
        return page;
    }

    private void BuildReport()
    {
        if (_dtpFrom.Value.Date > _dtpTo.Value.Date)
        {
            Ui.ShowError(this, "Начало периода позже его окончания.");
            return;
        }

        _report = _app.Reports.GetSalesReport(_dtpFrom.Value, _dtpTo.Value);
        _gridReport.Rows.Clear();
        foreach (var row in _report)
            _gridReport.Rows.Add(row.MovieTitle, row.Sessions, row.TicketsSold, Ui.Money(row.Revenue), $"{row.Occupancy:0.0} %");

        _lblReportTotal.Text = $"Итого: {_report.Sum(r => r.TicketsSold)} билетов на сумму {Ui.Money(_report.Sum(r => r.Revenue))}";
    }

    private void ExportReport()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "CSV (*.csv)|*.csv",
            FileName = $"Отчёт_{_dtpFrom.Value:yyyyMMdd}-{_dtpTo.Value:yyyyMMdd}.csv"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            _app.Reports.ExportCsv(_report, dialog.FileName);
            Ui.ShowInfo(this, "Отчёт сохранён: " + dialog.FileName);
        }
        catch (IOException ex)
        {
            Ui.ShowError(this, "Не удалось сохранить файл: " + ex.Message);
        }
    }
}
