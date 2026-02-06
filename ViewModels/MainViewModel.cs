using RestaurantArm.Wpf.Mvvm;
using RestaurantArm.Wpf.Services;

namespace RestaurantArm.Wpf.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    public ClientsViewModel Clients { get; }
    public AreasViewModel Areas { get; }
    public TablesViewModel Tables { get; }
    public ReservationsViewModel Reservations { get; }

    public MainViewModel(DbFactory db, ReservationService reservationService)
    {
        Clients = new ClientsViewModel(db);
        Areas = new AreasViewModel(db);
        Tables = new TablesViewModel(db);
        Reservations = new ReservationsViewModel(db, reservationService);
    }
}
