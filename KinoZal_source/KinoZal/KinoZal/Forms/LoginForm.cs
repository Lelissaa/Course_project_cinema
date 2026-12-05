using KinoZal.Services;
using KinoZal.UI;

namespace KinoZal.Forms;

/// <summary>Окно входа: вход по логину, регистрация или продолжение как гость.</summary>
public class LoginForm : Form
{
    private readonly AppServices _app;
    private readonly TextBox _txtLogin = new() { Width = 280 };
    private readonly TextBox _txtPassword = new() { Width = 280, UseSystemPasswordChar = true };

    public LoginForm(AppServices app)
    {
        _app = app;
        Ui.ApplyFormDefaults(this, "КиноЗал — вход", 440, 430);

        Controls.Add(Ui.Header("КиноЗал", "Вход в систему кинотеатра"));

        var lblLogin = Ui.Caption("Логин", 80, 95);
        _txtLogin.Location = new Point(80, 118);
        var lblPassword = Ui.Caption("Пароль", 80, 158);
        _txtPassword.Location = new Point(80, 181);

        var btnLogin = Ui.AccentButton("Войти", 280);
        btnLogin.Location = new Point(80, 228);
        btnLogin.Click += (_, _) => DoLogin();

        var btnRegister = Ui.SecondaryButton("Регистрация", 280);
        btnRegister.Location = new Point(80, 272);
        btnRegister.Click += (_, _) => OpenRegistration();

        var lnkGuest = new LinkLabel
        {
            Text = "Продолжить как гость (только просмотр афиши)",
            AutoSize = true, Location = new Point(80, 322), LinkColor = Ui.Accent
        };
        lnkGuest.LinkClicked += (_, _) =>
        {
            _app.Auth.LoginAsGuest();
            DialogResult = DialogResult.OK;
        };

        var lblHint = new Label
        {
            Text = "Демо-учётные записи: admin / admin123,\nkassir / kassir123, user / user123",
            AutoSize = true, Location = new Point(80, 362), ForeColor = Ui.Muted, Font = Ui.SmallFont
        };

        Controls.AddRange(new Control[] { lblLogin, _txtLogin, lblPassword, _txtPassword, btnLogin, btnRegister, lnkGuest, lblHint });
        AcceptButton = btnLogin;
    }

    private void DoLogin()
    {
        try
        {
            _app.Auth.Login(_txtLogin.Text.Trim(), _txtPassword.Text);
            DialogResult = DialogResult.OK;
        }
        catch (AuthException ex)
        {
            Ui.ShowError(this, ex.Message);
            _txtPassword.Clear();
            _txtPassword.Focus();
        }
    }

    private void OpenRegistration()
    {
        using var form = new RegisterForm(_app);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            Ui.ShowInfo(this, "Регистрация завершена. Добро пожаловать!");
            DialogResult = DialogResult.OK;
        }
    }
}
