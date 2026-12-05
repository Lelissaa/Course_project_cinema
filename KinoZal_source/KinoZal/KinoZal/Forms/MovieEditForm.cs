using KinoZal.Models;
using KinoZal.Services;
using KinoZal.UI;

namespace KinoZal.Forms;

/// <summary>Добавление и редактирование фильма.</summary>
public class MovieEditForm : Form
{
    private readonly AppServices _app;
    private readonly int _movieId;
    private readonly TextBox _txtTitle = new() { Width = 380 };
    private readonly ComboBox _cmbGenre = new() { Width = 180, DropDownStyle = ComboBoxStyle.DropDown };
    private readonly NumericUpDown _numDuration = new() { Width = 90, Minimum = 30, Maximum = 300, Value = 120 };
    private readonly ComboBox _cmbAge = new() { Width = 90, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _txtDirector = new() { Width = 270 };
    private readonly NumericUpDown _numYear = new() { Width = 90, Minimum = 1900, Maximum = 2100 };
    private readonly TextBox _txtDescription = new() { Width = 380, Height = 100, Multiline = true, ScrollBars = ScrollBars.Vertical };

    public MovieEditForm(AppServices app, Movie? movie)
    {
        _app = app;
        _movieId = movie?.Id ?? 0;
        Ui.ApplyFormDefaults(this, movie == null ? "Новый фильм" : "Редактирование фильма", 440, 520);
        Controls.Add(Ui.Header(movie == null ? "Новый фильм" : "Редактирование", "Карточка фильма для афиши"));

        foreach (string genre in app.Catalog.GetGenres())
            _cmbGenre.Items.Add(genre);
        _cmbAge.Items.AddRange(new object[] { "0+", "6+", "12+", "16+", "18+" });
        _numYear.Value = DateTime.Today.Year;

        Controls.Add(Ui.Caption("Название", 30, 88));
        _txtTitle.Location = new Point(30, 110);
        Controls.Add(Ui.Caption("Жанр", 30, 148));
        _cmbGenre.Location = new Point(30, 170);
        Controls.Add(Ui.Caption("Длительность, мин", 225, 148));
        _numDuration.Location = new Point(225, 170);
        Controls.Add(Ui.Caption("Возраст", 330, 148));
        _cmbAge.Location = new Point(330, 170);
        Controls.Add(Ui.Caption("Режиссёр", 30, 208));
        _txtDirector.Location = new Point(30, 230);
        Controls.Add(Ui.Caption("Год", 320, 208));
        _numYear.Location = new Point(320, 230);
        Controls.Add(Ui.Caption("Описание", 30, 268));
        _txtDescription.Location = new Point(30, 290);

        var btnSave = Ui.AccentButton("Сохранить", 180);
        btnSave.Location = new Point(30, 410);
        btnSave.Click += (_, _) => Save();
        var btnCancel = Ui.SecondaryButton("Отмена", 180);
        btnCancel.Location = new Point(230, 410);
        btnCancel.DialogResult = DialogResult.Cancel;
        CancelButton = btnCancel;

        Controls.AddRange(new Control[] { _txtTitle, _cmbGenre, _numDuration, _cmbAge, _txtDirector, _numYear, _txtDescription, btnSave, btnCancel });

        if (movie != null)
        {
            _txtTitle.Text = movie.Title;
            _cmbGenre.Text = movie.Genre;
            _numDuration.Value = Math.Clamp(movie.DurationMinutes, 30, 300);
            _cmbAge.SelectedItem = movie.AgeRating;
            _txtDirector.Text = movie.Director;
            _numYear.Value = Math.Clamp(movie.Year, 1900, 2100);
            _txtDescription.Text = movie.Description;
        }
        if (_cmbAge.SelectedIndex < 0)
            _cmbAge.SelectedIndex = 0;
    }

    private void Save()
    {
        var edited = new Movie
        {
            Id = _movieId,
            Title = _txtTitle.Text.Trim(),
            Genre = _cmbGenre.Text.Trim(),
            DurationMinutes = (int)_numDuration.Value,
            AgeRating = _cmbAge.SelectedItem as string ?? "0+",
            Director = _txtDirector.Text.Trim(),
            Year = (int)_numYear.Value,
            Description = _txtDescription.Text.Trim()
        };

        try
        {
            _app.Catalog.SaveMovie(edited);
            DialogResult = DialogResult.OK;
        }
        catch (CatalogException ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }
}
