using System.Text.RegularExpressions;
using KinoZal.Data;
using KinoZal.Models;

namespace KinoZal.Services;

/// <summary>Регистрация зрителей, вход и выход из системы.</summary>
public class AuthService
{
    private static readonly Regex LoginPattern = new("^[A-Za-z0-9_]{3,20}$");
    private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

    private readonly DataStore _store;

    public AuthService(DataStore store)
    {
        _store = store;
    }

    /// <summary>Текущий пользователь; null — гость.</summary>
    public User? CurrentUser { get; private set; }

    public bool IsGuest => CurrentUser == null;

    public User Login(string login, string password)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
            throw new AuthException("Введите логин и пароль.");

        var user = _store.Data.Users.FirstOrDefault(u =>
            string.Equals(u.Login, login, StringComparison.OrdinalIgnoreCase));

        if (user == null || !user.CheckPassword(password))
            throw new AuthException("Неверный логин или пароль.");

        CurrentUser = user;
        return user;
    }

    public void LoginAsGuest() => CurrentUser = null;

    public void Logout() => CurrentUser = null;

    public Viewer Register(string login, string password, string passwordRepeat,
                           string fullName, string email, string phone)
    {
        login = login.Trim();
        if (!LoginPattern.IsMatch(login))
            throw new AuthException("Логин: от 3 до 20 латинских букв, цифр или знака подчёркивания.");
        if (_store.Data.Users.Any(u => string.Equals(u.Login, login, StringComparison.OrdinalIgnoreCase)))
            throw new AuthException("Пользователь с таким логином уже существует.");
        if (password.Length < 6)
            throw new AuthException("Пароль должен содержать не менее 6 символов.");
        if (password != passwordRepeat)
            throw new AuthException("Пароли не совпадают.");
        if (string.IsNullOrWhiteSpace(fullName))
            throw new AuthException("Укажите имя и фамилию.");
        if (!EmailPattern.IsMatch(email.Trim()))
            throw new AuthException("Укажите корректный адрес электронной почты.");

        var viewer = new Viewer
        {
            Id = _store.NextUserId(),
            Login = login,
            PasswordHash = PasswordHasher.Hash(password),
            FullName = fullName.Trim(),
            Email = email.Trim(),
            Phone = phone.Trim(),
            BonusPoints = 0
        };
        _store.Data.Users.Add(viewer);
        _store.Save();

        CurrentUser = viewer;
        return viewer;
    }
}
