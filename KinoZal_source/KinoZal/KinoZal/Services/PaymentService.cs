using System.Globalization;

namespace KinoZal.Services;

public record PaymentResult(bool Success, string Message, string TransactionId);

/// <summary>
/// Приём оплаты банковской картой. В учебной версии платёжный шлюз эмулируется:
/// проверяются формат номера (алгоритм Луна), срок действия и CVV.
/// </summary>
public class PaymentService
{
    /// <summary>Какую долю заказа можно оплатить бонусами.</summary>
    public const decimal MaxBonusShare = 0.5m;

    public PaymentResult Pay(string cardNumber, string expiry, string cvv, decimal amount)
    {
        string digits = new string(cardNumber.Where(char.IsDigit).ToArray());
        if (digits.Length != 16 || !LuhnCheck(digits))
            return new PaymentResult(false, "Неверный номер карты.", "");

        if (!TryParseExpiry(expiry, out DateTime lastDay) || lastDay < DateTime.Today)
            return new PaymentResult(false, "Срок действия карты истёк или указан неверно (ММ/ГГ).", "");

        if (cvv.Length != 3 || !cvv.All(char.IsDigit))
            return new PaymentResult(false, "CVV-код должен состоять из трёх цифр.", "");

        if (amount <= 0)
            return new PaymentResult(false, "Сумма к оплате должна быть больше нуля.", "");

        string transactionId = "TX" + DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        return new PaymentResult(true, "Оплата прошла успешно.", transactionId);
    }

    /// <summary>Сколько бонусов можно списать при заданной сумме заказа.</summary>
    public static int MaxBonusFor(decimal total, int available) =>
        (int)Math.Min(available, Math.Floor(total * MaxBonusShare));

    /// <summary>Проверка контрольной цифры номера карты по алгоритму Луна.</summary>
    public static bool LuhnCheck(string digits)
    {
        int sum = 0;
        bool doubleIt = false;
        for (int i = digits.Length - 1; i >= 0; i--)
        {
            int d = digits[i] - '0';
            if (doubleIt)
            {
                d *= 2;
                if (d > 9) d -= 9;
            }
            sum += d;
            doubleIt = !doubleIt;
        }
        return sum % 10 == 0;
    }

    private static bool TryParseExpiry(string text, out DateTime lastDay)
    {
        lastDay = DateTime.MinValue;
        string[] parts = text.Split('/');
        if (parts.Length != 2) return false;
        if (!int.TryParse(parts[0].Trim(), out int month) || month < 1 || month > 12) return false;
        if (!int.TryParse(parts[1].Trim(), out int year) || year < 0 || year > 99) return false;
        var firstDay = new DateTime(2000 + year, month, 1);
        lastDay = firstDay.AddMonths(1).AddDays(-1);
        return true;
    }
}
