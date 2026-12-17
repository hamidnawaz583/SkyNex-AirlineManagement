
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using SkyNex.AirlineManagement.Models;
using SkyNex.AirlineManagement.Views;

namespace SkyNex.AirlineManagement
{
    public partial class MainWindow : Window
    {
        private readonly User _currentUser;
        private bool IsAdministrator => string.Equals(
            _currentUser.Role, "Administrator", StringComparison.OrdinalIgnoreCase);

        public MainWindow(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser;
            UserNameText.Text = currentUser.FullName;
            UserRoleText.Text = currentUser.Role;
            UserInitialsText.Text = GetInitials(currentUser.FullName);
            AdminNavButton.Visibility = IsAdministrator
                ? Visibility.Visible
                : Visibility.Collapsed;

            NavigateTo("Dashboard");
        }

        private void Navigation_Click(object sender, RoutedEventArgs e)
        {
            if (sender is ToggleButton button &&
                button.Tag is string page)
            {
                NavigateTo(page);
            }
        }

        private void NavigateTo(string page)
        {
            if (page == "Admin" && !IsAdministrator)
            {
                MessageBox.Show("Administrator access is required to open this page.",
                    "Access denied", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            UserControl view = page switch
            {
                "Dashboard" => new DashboardView(_currentUser),
                "Flights" => new FlightsView(),
                "Fleet" => new FleetView(),
                "Schedule" => new ScheduleView(),
                "Gates" => new GatesView(),
                "Alerts" => new AlertsView(),
                "Reports" => new ReportsView(),
                "Admin" => new AdminView(_currentUser),
                _ => new DashboardView(_currentUser)
            };

            foreach (object child in NavigationStack.Children)
            {
                if (child is ToggleButton navigationButton && navigationButton.Tag is string navPage)
                    navigationButton.IsChecked = navPage == page;
            }

            MainContent.Content = view;
        }

        private void Window_MouseLeftButtonDown(
            object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // Allow dragging only from the custom title bar.
            if (e.GetPosition(this).Y <= 42 &&
                e.OriginalSource is not Button)
            {
                if (e.ClickCount == 2)
                {
                    ToggleMaximize();
                }
                else
                {
                    DragMove();
                }
            }
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void Maximize_Click(object sender, RoutedEventArgs e)
        {
            ToggleMaximize();
        }

        private void ToggleMaximize()
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Sign out of SkyNex Airlines?", "Sign out",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                (Application.Current as App)?.SignOut();
        }

        private static string GetInitials(string fullName)
        {
            string[] parts = (fullName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "SN";
            if (parts.Length == 1) return parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();
            return string.Concat(parts[0][0], parts[^1][0]).ToUpperInvariant();
        }
    }
}
