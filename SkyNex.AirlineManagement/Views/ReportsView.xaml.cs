
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using SkyNex.AirlineManagement.Data;
using SkyNex.AirlineManagement.Models;

namespace SkyNex.AirlineManagement.Views
{
    public partial class ReportsView : UserControl
    {
        private List<FlightReportRow> _currentRows = new();

        public ReportsView()
        {
            InitializeComponent();
            LoadReport();
        }

        private void LoadReport()
        {
            try
            {
                using var db = new AirlineDbContext();

                var allFlights = db.Flights
                    .AsNoTracking()
                    .ToList();

                var selectedFlights = FilterFlightsByPeriod(allFlights);

                int total = selectedFlights.Count;

                int completed = selectedFlights.Count(f =>
                    IsStatus(f.Status, "Completed") ||
                    IsStatus(f.Status, "Arrived") ||
                    IsStatus(f.Status, "Landed"));

                int delayed = selectedFlights.Count(f =>
                    IsStatus(f.Status, "Delayed"));

                int cancelled = selectedFlights.Count(f =>
                    IsStatus(f.Status, "Cancelled") ||
                    IsStatus(f.Status, "Canceled"));

                TotalFlightsText.Text = total.ToString();
                CompletedFlightsText.Text = completed.ToString();
                DelayedFlightsText.Text = delayed.ToString();
                CancelledFlightsText.Text = cancelled.ToString();

                TotalAircraftText.Text = db.Aircraft.Count().ToString();

                double completionRate = total == 0
                    ? 0
                    : (double)completed / total * 100;

                CompletionRateText.Text =
                    $"{completionRate:0.0}%";

                LoadAverageDuration(selectedFlights);

                LoadStatusChart(selectedFlights);

                LoadRouteChart(selectedFlights);

                LoadFlightTable(selectedFlights);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Unable to generate the operational report.\n\n{ex.Message}",
                    "SkyNex Analytics",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private List<Flight> FilterFlightsByPeriod(List<Flight> flights)
        {
            string period =
                (PeriodInput.SelectedItem as ComboBoxItem)?
                .Content?.ToString() ?? "All Time";

            DateTime now = DateTime.Now;

            return period switch
            {
                "Today" => flights
                    .Where(f =>
                        f.DepartureTime.Date == now.Date)
                    .ToList(),

                "Last 7 Days" => flights
                    .Where(f =>
                        f.DepartureTime >= now.AddDays(-7) &&
                        f.DepartureTime <= now)
                    .ToList(),

                "Last 30 Days" => flights
                    .Where(f =>
                        f.DepartureTime >= now.AddDays(-30) &&
                        f.DepartureTime <= now)
                    .ToList(),

                _ => flights
                    .OrderByDescending(f => f.DepartureTime)
                    .ToList()
            };
        }

        private bool IsStatus(string? actualStatus, string expectedStatus)
        {
            return string.Equals(
                actualStatus?.Trim(),
                expectedStatus,
                StringComparison.OrdinalIgnoreCase);
        }

        private void LoadAverageDuration(List<Flight> flights)
        {
            var validDurations = flights
                .Where(f => f.ArrivalTime > f.DepartureTime)
                .Select(f => (f.ArrivalTime - f.DepartureTime).TotalMinutes)
                .ToList();

            if (validDurations.Count == 0)
            {
                AverageDurationText.Text = "0h 0m";
                return;
            }

            double averageMinutes = validDurations.Average();

            int hours = (int)(averageMinutes / 60);
            int minutes = (int)(averageMinutes % 60);

            AverageDurationText.Text = $"{hours}h {minutes}m";
        }

        private void LoadStatusChart(List<Flight> flights)
        {
            var statusGroups = flights
                .GroupBy(f =>
                    string.IsNullOrWhiteSpace(f.Status)
                        ? "Unknown"
                        : f.Status.Trim())
                .Select(g => new
                {
                    Label = g.Key,
                    Count = g.Count()
                })
                .OrderByDescending(g => g.Count)
                .ToList();

            int maximum = statusGroups.Count == 0
                ? 1
                : statusGroups.Max(g => g.Count);

            var chartItems = statusGroups.Select(g =>
                new ChartItem
                {
                    Label = g.Label,
                    Count = g.Count,
                    BarWidth = Math.Max(5, (double)g.Count / maximum * 260),
                    BarBrush = GetStatusBrush(g.Label)
                }).ToList();

            StatusChart.ItemsSource = chartItems;

            StatusChartEmptyText.Visibility =
                chartItems.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        private Brush GetStatusBrush(string status)
        {
            if (IsStatus(status, "Completed") ||
                IsStatus(status, "Arrived") ||
                IsStatus(status, "Landed"))
                return Brushes.MediumSeaGreen;

            if (IsStatus(status, "Delayed"))
                return Brushes.Goldenrod;

            if (IsStatus(status, "Cancelled") ||
                IsStatus(status, "Canceled"))
                return Brushes.IndianRed;

            if (IsStatus(status, "Scheduled"))
                return Brushes.SteelBlue;

            return Brushes.MediumTurquoise;
        }

        private void LoadRouteChart(List<Flight> flights)
        {
            var routes = flights
                .GroupBy(f =>
                    $"{f.Origin} → {f.Destination}")
                .Select(g => new
                {
                    Label = g.Key,
                    Count = g.Count()
                })
                .OrderByDescending(g => g.Count)
                .Take(5)
                .ToList();

            int maximum = routes.Count == 0
                ? 1
                : routes.Max(r => r.Count);

            var chartItems = routes.Select(r =>
                new ChartItem
                {
                    Label = r.Label,
                    Count = r.Count,
                    BarWidth = Math.Max(5, (double)r.Count / maximum * 260),
                    BarBrush = Brushes.DeepSkyBlue
                }).ToList();

            RouteChart.ItemsSource = chartItems;

            RouteChartEmptyText.Visibility =
                chartItems.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        private void LoadFlightTable(List<Flight> flights)
        {
            _currentRows = flights
                .OrderByDescending(f => f.DepartureTime)
                .Select(f =>
                {
                    TimeSpan duration =
                        f.ArrivalTime > f.DepartureTime
                            ? f.ArrivalTime - f.DepartureTime
                            : TimeSpan.Zero;

                    return new FlightReportRow
                    {
                        FlightNumber = f.FlightNumber,
                        Origin = f.Origin,
                        Destination = f.Destination,
                        Departure = f.DepartureTime.ToString(
                            "dd MMM yyyy | hh:mm tt"),
                        Arrival = f.ArrivalTime.ToString(
                            "dd MMM yyyy | hh:mm tt"),
                        Duration = $"{(int)duration.TotalHours}h {duration.Minutes}m",
                        Status = f.Status
                    };
                })
                .ToList();

            ReportsDataGrid.ItemsSource = _currentRows;

            ReportEmptyText.Visibility =
                _currentRows.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        private void PeriodInput_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (IsInitialized)
                LoadReport();
        }

        private void RefreshReport_Click(
            object sender,
            RoutedEventArgs e)
        {
            LoadReport();

            MessageBox.Show(
                "The report has been refreshed.",
                "SkyNex Analytics",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void ExportCsv_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_currentRows.Count == 0)
            {
                MessageBox.Show(
                    "There are no flight records to export.",
                    "SkyNex Analytics",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Title = "Export SkyNex Flight Report",
                FileName = $"SkyNex_Flight_Report_{DateTime.Now:yyyyMMdd_HHmm}.csv",
                Filter = "CSV Files (*.csv)|*.csv",
                DefaultExt = ".csv",
                AddExtension = true
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                var csv = new StringBuilder();

                csv.AppendLine(
                    "Flight Number,Origin,Destination,Departure,Arrival,Duration,Status");

                foreach (var row in _currentRows)
                {
                    string line = string.Join(",",
                        EscapeCsv(row.FlightNumber),
                        EscapeCsv(row.Origin),
                        EscapeCsv(row.Destination),
                        EscapeCsv(row.Departure),
                        EscapeCsv(row.Arrival),
                        EscapeCsv(row.Duration),
                        EscapeCsv(row.Status));

                    csv.AppendLine(line);
                }

                File.WriteAllText(
                    dialog.FileName,
                    csv.ToString(),
                    new UTF8Encoding(true));

                MessageBox.Show(
                    $"Report exported successfully.\n\n{dialog.FileName}",
                    "Export Complete",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Unable to export the report.\n\n{ex.Message}",
                    "Export Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private string EscapeCsv(string? value)
        {
            value ??= "";

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private class ChartItem
        {
            public string Label { get; set; } = "";
            public int Count { get; set; }
            public double BarWidth { get; set; }
            public Brush BarBrush { get; set; } = Brushes.DeepSkyBlue;
        }

        private class FlightReportRow
        {
            public string FlightNumber { get; set; } = "";
            public string Origin { get; set; } = "";
            public string Destination { get; set; } = "";
            public string Departure { get; set; } = "";
            public string Arrival { get; set; } = "";
            public string Duration { get; set; } = "";
            public string Status { get; set; } = "";
        }
    }
}
