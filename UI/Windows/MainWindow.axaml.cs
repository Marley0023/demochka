using Avalonia.Controls;
using System;
using System.Threading.Tasks;

namespace demo1;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        guestButton.Click += (_, _) =>
        {
            var w = new MainMenuWindow(AppRole.Guest, "Гость", null);
            w.Show();
            Close();
        };

        loginButton.Click += async (_, _) => await OnLoginAsync();
    }

    private static AppRole MapRole(string? roleName)
    {
        var s = (roleName ?? "").Trim().ToLowerInvariant();
        if (s.Contains("admin") || s.Contains("админ"))
            return AppRole.Admin;
        if (s.Contains("manager") || s.Contains("менедж"))
            return AppRole.Manager;
        return AppRole.Client;
    }

    private async Task OnLoginAsync()
    {
        var login = loginBox.Text?.Trim() ?? "";
        var password = passwordBox.Text ?? "";

        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка входа", "Введите логин и пароль.");
            return;
        }

        try
        {
            var auth = await Db.AuthenticateUserAsync(login, password);
            if (auth == null)
            {
                await Dialogs.ShowErrorAsync(this, "Ошибка входа", "Неверный логин или пароль.");
                return;
            }

            var role = MapRole(auth.RoleName);
            var w = new MainMenuWindow(role, auth.FullName, auth.UserId);
            w.Show();
            Close();
        }
        catch (Exception ex)
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка", ex.Message);
        }
    }
}