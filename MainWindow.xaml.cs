using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SkyNex.AirlineManagement.Data;
using SkyNex.AirlineManagement.Views;

namespace SkyNex.AirlineManagement
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            DatabaseInitializer.Initialize();

            NavigateTo("Dashboard");
        }

        private void Navigation_Click(
            object sender, RoutedEventArgs e)
        {
            if (sender is Button button &&
                button.Tag is string page)
            {
                NavigateTo(page);
            }
        }

        private void NavigateTo(string page)
        {
            UserControl view = page switch
            {
                "Dashboard" => new DashboardView(),
                "Flights" => new FlightsView(),
                "Fleet" => new FleetView(),
                "Schedule" => new ScheduleView(),
                "Gates" => new GatesView(),
                "Alerts" => new AlertsView(),
                "Reports" => new ReportsView(),
                "Admin" => new AdminView(),
                _ => new DashboardView()
            };

            MainContent.Content = view;
        }
    }
}
