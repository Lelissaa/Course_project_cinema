using KinoZal.Data;

namespace KinoZal.Services;

/// <summary>Набор сервисов приложения, передаваемый в формы.</summary>
public sealed class AppServices
{
    public AppServices(DataStore store)
    {
        Store = store;
        Auth = new AuthService(store);
        Booking = new BookingService(store);
        Payment = new PaymentService();
        Catalog = new CatalogService(store);
        Reports = new ReportService(store);
    }

    public DataStore Store { get; }
    public AuthService Auth { get; }
    public BookingService Booking { get; }
    public PaymentService Payment { get; }
    public CatalogService Catalog { get; }
    public ReportService Reports { get; }
}
