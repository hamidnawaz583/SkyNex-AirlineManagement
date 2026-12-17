
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Mapsui;
using Mapsui.Tiling;
using SkyNex.AirlineManagement.Data;
using SkyNex.AirlineManagement.Models;

namespace SkyNex.AirlineManagement.Views
{
    public partial class DashboardView : UserControl
    {
        private readonly bool _isAdministrator;

        public DashboardView(User currentUser)
        {
            InitializeComponent();
            _isAdministrator = string.Equals(currentUser.Role, "Administrator",
                StringComparison.OrdinalIgnoreCase);
            AdminOverviewPanel.Visibility = _isAdministrator
                ? Visibility.Visible
                : Visibility.Collapsed;

            InitializeMap();
            LoadDashboardStatistics();
            LoadUpcomingFlights();
            LoadOperationalAlerts();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadDashboardStatistics();
            LoadUpcomingFlights();
            LoadOperationalAlerts();
        }

        private void InitializeMap()
        {
            var map = new Mapsui.Map();

            map.Layers.Add(OpenStreetMap.CreateTileLayer());

            AirlineMap.Map = map;
        }

        private void LoadDashboardStatistics()
        {
            try
            {
                using var db = new AirlineDbContext();

                var flights = db.Flights.ToList();

                TotalFlightsText.Text = flights.Count.ToString();

                ActiveFlightsText.Text = flights.Count(f =>
                    !string.IsNullOrWhiteSpace(f.Status) &&
                    (
                        f.Status.Contains("active", StringComparison.OrdinalIgnoreCase) ||
                        f.Status.Contains("airborne", StringComparison.OrdinalIgnoreCase) ||
                        f.Status.Contains("in air", StringComparison.OrdinalIgnoreCase)
                    )).ToString();

                DelayedFlightsText.Text = flights.Count(f =>
                    !string.IsNullOrWhiteSpace(f.Status) &&
                    f.Status.Contains("delayed", StringComparison.OrdinalIgnoreCase)
                ).ToString();

                TotalAircraftText.Text = db.Aircraft.Count().ToString();

                if (_isAdministrator)
                {
                    ActiveUsersText.Text = db.Users.Count(user =>
                        user.IsActive && user.Role != "Administrator").ToString();
                    OpenAlertsText.Text = db.Alerts.Count(alert => !alert.IsResolved).ToString();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to load dashboard statistics.\n\n" + ex.Message,
                    "Dashboard Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void LoadOperationalAlerts()
        {
            try
            {
                using var db = new AirlineDbContext();
                var alerts = db.Alerts
                    .Where(alert => !alert.IsResolved)
                    .OrderByDescending(alert => alert.CreatedAt)
                    .Take(5)
                    .ToList();

                OperationalAlertsPanel.ItemsSource = alerts.Select(alert => new
                {
                    alert.Severity,
                    alert.Message,
                    AlertTime = alert.CreatedAt.ToString("dd MMM | hh:mm tt")
                }).ToList();
                AlertsEmptyText.Visibility = alerts.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to load operational alerts.\n\n" + ex.Message,
                    "Dashboard Alert Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadUpcomingFlights()
        {
            try
            {
                using var db = new AirlineDbContext();

                var upcomingFlights = db.Flights
                    .Where(f => f.DepartureTime >= DateTime.Now)
                    .OrderBy(f => f.DepartureTime)
                    .Take(5)
                    .ToList();

                UpcomingFlightsPanel.ItemsSource = upcomingFlights.Select(f => new
                {
                    f.FlightNumber,
                    Route = $"{f.Origin} → {f.Destination}",
                    Departure = f.DepartureTime.ToString("dd MMM yyyy | hh:mm tt"),
                    f.Status
                }).ToList();

                UpcomingFlightsEmptyText.Visibility =
                    upcomingFlights.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to load upcoming flights.\n\n" + ex.Message,
                    "Flight Loading Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
