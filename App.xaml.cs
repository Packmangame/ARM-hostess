using Microsoft.Extensions.Configuration;
using RestaurantArm.Wpf.Services;
using RestaurantArm.Wpf.ViewModels;
using System.IO;
using System.Windows;

namespace RestaurantArm.Wpf;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var cfg = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .Build();

        var dbFactory = new DbFactory(cfg);
        var reservationService = new ReservationService(dbFactory);

        var vm = new MainViewModel(dbFactory, reservationService);

        var window = new MainWindow
        {
            DataContext = vm
        };
        window.Show();

        // Auto-load initial data
        vm.Clients.LoadCommand.Execute(null);
        vm.Areas.LoadCommand.Execute(null);
        vm.Tables.LoadCommand.Execute(null);
        vm.Reservations.LoadCommand.Execute(null);
    }
}
