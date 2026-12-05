namespace KinoZal.Services;

/// <summary>Ошибка входа или регистрации, текст показывается пользователю.</summary>
public class AuthException : Exception
{
    public AuthException(string message) : base(message) { }
}

/// <summary>Нарушение правил бронирования, продажи или возврата билетов.</summary>
public class BookingException : Exception
{
    public BookingException(string message) : base(message) { }
}

/// <summary>Нарушение правил ведения репертуара и расписания.</summary>
public class CatalogException : Exception
{
    public CatalogException(string message) : base(message) { }
}
