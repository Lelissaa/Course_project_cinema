using System.Text.Json.Serialization;

namespace KinoZal.Models;

/// <summary>
/// Базовый класс пользователя системы. Конкретные роли — зритель и сотрудник.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(Viewer), "viewer")]
[JsonDerivedType(typeof(Employee), "employee")]
public abstract class User
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";

    /// <summary>Название роли для отображения в интерфейсе.</summary>
    [JsonIgnore]
    public abstract string RoleName { get; }

    public bool CheckPassword(string password) =>
        PasswordHash == PasswordHasher.Hash(password);
}

/// <summary>Зарегистрированный зритель: покупает билеты и копит бонусы.</summary>
public class Viewer : User
{
    public string Phone { get; set; } = "";
    public int BonusPoints { get; set; }

    [JsonIgnore]
    public override string RoleName => "зритель";
}

/// <summary>Сотрудник кинотеатра: кассир или администратор.</summary>
public class Employee : User
{
    public bool IsAdmin { get; set; }

    [JsonIgnore]
    public override string RoleName => IsAdmin ? "администратор" : "кассир";
}
