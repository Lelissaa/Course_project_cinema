namespace KinoZal.UI;

/// <summary>Единое оформление окон: цвета, шрифты и фабрики элементов управления.</summary>
public static class Ui
{
    public static readonly Color Dark = Color.FromArgb(30, 30, 46);
    public static readonly Color Accent = Color.FromArgb(183, 28, 48);
    public static readonly Color Back = Color.FromArgb(246, 246, 250);
    public static readonly Color Muted = Color.FromArgb(110, 110, 125);

    public static readonly Color SeatFree = Color.FromArgb(67, 160, 71);
    public static readonly Color SeatVip = Color.FromArgb(123, 82, 196);
    public static readonly Color SeatTaken = Color.FromArgb(176, 176, 186);
    public static readonly Color SeatSelected = Color.FromArgb(245, 145, 0);

    public static readonly Font BaseFont = new("Segoe UI", 10f);
    public static readonly Font SmallFont = new("Segoe UI", 8.5f);
    public static readonly Font HeaderFont = new("Segoe UI Semibold", 12f);
    public static readonly Font TitleFont = new("Segoe UI Semibold", 18f);

    public static void ApplyFormDefaults(Form form, string title, int width, int height)
    {
        form.Text = title;
        form.Font = BaseFont;
        form.BackColor = Back;
        form.StartPosition = FormStartPosition.CenterScreen;
        form.ClientSize = new Size(width, height);
        form.FormBorderStyle = FormBorderStyle.FixedSingle;
        form.MaximizeBox = false;
    }

    /// <summary>Тёмная шапка окна с названием и подзаголовком.</summary>
    public static Panel Header(string title, string subtitle)
    {
        var panel = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = Dark };
        var lblTitle = new Label
        {
            Text = title, ForeColor = Color.White, Font = TitleFont,
            AutoSize = true, Location = new Point(20, 8)
        };
        var lblSub = new Label
        {
            Text = subtitle, ForeColor = Color.FromArgb(200, 200, 215), Font = BaseFont,
            AutoSize = true, Location = new Point(23, 43)
        };
        var stripe = new Panel { Dock = DockStyle.Bottom, Height = 4, BackColor = Accent };
        panel.Controls.Add(lblTitle);
        panel.Controls.Add(lblSub);
        panel.Controls.Add(stripe);
        return panel;
    }

    public static Button AccentButton(string text, int width = 150)
    {
        var button = new Button
        {
            Text = text, Width = width, Height = 34,
            BackColor = Accent, ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    public static Button SecondaryButton(string text, int width = 150)
    {
        var button = new Button
        {
            Text = text, Width = width, Height = 34,
            BackColor = Color.White, ForeColor = Dark,
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(190, 190, 205);
        return button;
    }

    public static Label Caption(string text, int x, int y) =>
        new() { Text = text, AutoSize = true, Location = new Point(x, y), ForeColor = Muted };

    public static DataGridView Grid()
    {
        var grid = new DataGridView
        {
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Dark;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9.5f);
        grid.ColumnHeadersHeight = 32;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 224, 178);
        grid.DefaultCellStyle.SelectionForeColor = Color.Black;
        return grid;
    }

    public static void ShowError(IWin32Window owner, string message) =>
        MessageBox.Show(owner, message, "КиноЗал", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static void ShowInfo(IWin32Window owner, string message) =>
        MessageBox.Show(owner, message, "КиноЗал", MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static bool Confirm(IWin32Window owner, string message) =>
        MessageBox.Show(owner, message, "КиноЗал", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    public static string Money(decimal value) => $"{value:0} ₽";
}
