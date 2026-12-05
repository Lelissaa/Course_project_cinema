using KinoZal.Services;
using KinoZal.UI;

namespace KinoZal.Forms;

/// <summary>Регистрация нового зрителя.</summary>
public class RegisterForm : Form
{
    private readonly AppServices _app;
    private readonly TextBox _txtName = new() { Width = 300 };
    private readonly TextBox _txtEmail = new() { Width = 300 };
    private readonly MaskedTextBox _txtPhone = new() { Width = 300, Mask = "+7 (000) 000-00-00" };
    private readonly TextBox _txtLogin = new() { Width = 300 };
    private readonly TextBox _txtPassword = new() { Width = 300, UseSystemPasswordChar = true };
    private readonly TextBox _txtPassword2 = new() { Width = 300, UseSystemPasswordChar = true };

    public RegisterForm(AppServices app)
    {
        _app = app;
        Ui.ApplyFormDefaults(this, "КиноЗал — регистрация", 460, 560);
        Controls.Add(Ui.Header("Регистрация", "Создание учётной записи зрителя"));

        int y = 90;
        AddField("Имя и фамилия", _txtName, ref y);
        AddField("Электронная почта", _txtEmail, ref y);
        AddField("Телефон", _txtPhone, ref y);
        AddField("Логин (латиница, цифры)", _txtLogin, ref y);
        AddField("Пароль (не менее 6 символов)", _txtPassword, ref y);
        AddField("Повтор пароля", _txtPassword2, ref y);

        var btnOk = Ui.AccentButton("Зарегистрироваться", 300);
        btnOk.Location = new Point(80, y + 8);
        btnOk.Click += (_, _) => DoRegister();

        var btnCancel = Ui.SecondaryButton("Отмена", 300);
        btnCancel.Location = new Point(80, y + 50);
        btnCancel.DialogResult = DialogResult.Cancel;

        Controls.Add(btnOk);
        Controls.Add(btnCancel);
        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }

    private void AddField(string caption, Control input, ref int y)
    {
        Controls.Add(Ui.Caption(caption, 80, y));
        input.Location = new Point(80, y + 22);
        Controls.Add(input);
        y += 62;
    }

    private void DoRegister()
    {
        try
        {
            _app.Auth.Register(_txtLogin.Text, _txtPassword.Text, _txtPassword2.Text,
                _txtName.Text, _txtEmail.Text, _txtPhone.Text);
            DialogResult = DialogResult.OK;
        }
        catch (AuthException ex)
        {
            Ui.ShowError(this, ex.Message);
        }
    }
}
