using KinoZal.Data;
using KinoZal.Forms;
using KinoZal.Services;

namespace KinoZal;

internal static class Program
{
    /// <summary>Точка входа: вход в систему → главное окно; после «Выйти» снова окно входа.</summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var store = new DataStore(DataStore.DefaultPath);
        try
        {
            store.Load();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось открыть файл данных:\n" + ex.Message, "КиноЗал",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var app = new AppServices(store);
        app.Booking.ExpireOverdueBookings(DateTime.Now);

        while (true)
        {
            using (var login = new LoginForm(app))
            {
                if (login.ShowDialog() != DialogResult.OK)
                    return;
            }

            using var main = new MainForm(app);
            main.ShowDialog();
            if (!main.LogoutRequested)
                return;
            app.Auth.Logout();
        }
    }
}
