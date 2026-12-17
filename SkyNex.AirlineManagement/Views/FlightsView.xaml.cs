
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using SkyNex.AirlineManagement.Data;
using SkyNex.AirlineManagement.Models;

namespace SkyNex.AirlineManagement.Views
{
    public partial class FlightsView : UserControl
    {
        private Flight? selectedFlight;

        public FlightsView()
        {
            InitializeComponent();
            LoadFlights();
        }

        private void LoadFlights()
        {
            try
            {
                using var db = new AirlineDbContext();

                var flights = db.Flights
                    .AsNoTracking()
                    .OrderBy(f => f.DepartureTime)
                    .ToList();

                FlightsDataGrid.ItemsSource = flights;
                UpdateEmptyState();

                TotalFlightsText.Text = flights.Count.ToString();

                ScheduledFlightsText.Text = flights.Count(f =>
                    f.Status.Equals("Scheduled", StringComparison.OrdinalIgnoreCase)
                ).ToString();

                DelayedFlightsText.Text = flights.Count(f =>
                    f.Status.Equals("Delayed", StringComparison.OrdinalIgnoreCase)
                ).ToString();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Unable to load flights.\n\n{ex.Message}",
                    "SkyNex Flight Management",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private bool ValidateForm(out DateTime departure, out DateTime arrival)
        {
            departure = DateTime.MinValue;
            arrival = DateTime.MinValue;

            if (string.IsNullOrWhiteSpace(FlightNumberInput.Text) ||
                string.IsNullOrWhiteSpace(OriginInput.Text) ||
                string.IsNullOrWhiteSpace(DestinationInput.Text))
            {
                MessageBox.Show(
                    "Flight number, origin and destination are required.",
                    "Validation",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            if (!DateTime.TryParse(DepartureInput.Text, out departure))
            {
                MessageBox.Show(
                    "Enter a valid departure date and time.\nExample: 2026-12-15 09:30",
                    "Invalid Departure",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            if (!DateTime.TryParse(ArrivalInput.Text, out arrival))
            {
                MessageBox.Show(
                    "Enter a valid arrival date and time.\nExample: 2026-12-15 11:30",
                    "Invalid Arrival",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            if (arrival <= departure)
            {
                MessageBox.Show(
                    "Arrival time must be later than departure time.",
                    "Invalid Schedule",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            return true;
        }

        private string GetSelectedStatus()
        {
            return (StatusInput.SelectedItem as ComboBoxItem)?.Content?.ToString()
                   ?? "Scheduled";
        }

        private void AddFlight_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateForm(out DateTime departure, out DateTime arrival))
                return;

            try
            {
                using var db = new AirlineDbContext();

                string flightNumber = FlightNumberInput.Text.Trim();

                bool alreadyExists = db.Flights.Any(f =>
                    f.FlightNumber == flightNumber);

                if (alreadyExists)
                {
                    MessageBox.Show(
                        "This flight number already exists.",
                        "Duplicate Flight",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                var flight = new Flight
                {
                    FlightNumber = flightNumber,
                    Origin = OriginInput.Text.Trim(),
                    Destination = DestinationInput.Text.Trim(),
                    DepartureTime = departure,
                    ArrivalTime = arrival,
                    Status = GetSelectedStatus(),
                    AircraftRegistration = AircraftInput.Text.Trim(),
                    Gate = GateInput.Text.Trim()
                };

                db.Flights.Add(flight);
                db.SaveChanges();

                MessageBox.Show(
                    "Flight successfully added.",
                    "SkyNex Operations",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                ClearForm();
                LoadFlights();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Unable to add flight.\n\n{ex.Message}",
                    "Database Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void UpdateFlight_Click(object sender, RoutedEventArgs e)
        {
            if (selectedFlight == null)
            {
                MessageBox.Show(
                    "Please select a flight from the table first.",
                    "Select Flight",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (!ValidateForm(out DateTime departure, out DateTime arrival))
                return;

            try
            {
                using var db = new AirlineDbContext();

                var flight = db.Flights.Find(selectedFlight.FlightId);

                if (flight == null)
                {
                    MessageBox.Show("Flight record was not found.");
                    LoadFlights();
                    return;
                }

                string flightNumber = FlightNumberInput.Text.Trim();

                bool duplicate = db.Flights.Any(f =>
                    f.FlightNumber == flightNumber &&
                    f.FlightId != flight.FlightId);

                if (duplicate)
                {
                    MessageBox.Show(
                        "Another flight already uses this flight number.",
                        "Duplicate Flight",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                flight.FlightNumber = flightNumber;
                flight.Origin = OriginInput.Text.Trim();
                flight.Destination = DestinationInput.Text.Trim();
                flight.DepartureTime = departure;
                flight.ArrivalTime = arrival;
                flight.Status = GetSelectedStatus();
                flight.AircraftRegistration = AircraftInput.Text.Trim();
                flight.Gate = GateInput.Text.Trim();

                db.SaveChanges();

                MessageBox.Show(
                    "Flight information updated successfully.",
                    "SkyNex Operations",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                ClearForm();
                LoadFlights();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Unable to update flight.\n\n{ex.Message}",
                    "Database Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void DeleteFlight_Click(object sender, RoutedEventArgs e)
        {
            if (selectedFlight == null)
            {
                MessageBox.Show(
                    "Please select a flight to delete.",
                    "Select Flight",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var result = MessageBox.Show(
                $"Are you sure you want to delete flight {selectedFlight.FlightNumber}?",
                "Confirm Deletion",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using var db = new AirlineDbContext();

                var flight = db.Flights.Find(selectedFlight.FlightId);

                if (flight != null)
                {
                    db.Flights.Remove(flight);
                    db.SaveChanges();
                }

                ClearForm();
                LoadFlights();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Unable to delete flight.\n\n{ex.Message}",
                    "Database Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void FlightsDataGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            selectedFlight = FlightsDataGrid.SelectedItem as Flight;

            if (selectedFlight == null)
                return;

            FlightNumberInput.Text = selectedFlight.FlightNumber;
            OriginInput.Text = selectedFlight.Origin;
            DestinationInput.Text = selectedFlight.Destination;

            DepartureInput.Text =
                selectedFlight.DepartureTime.ToString("yyyy-MM-dd HH:mm");

            ArrivalInput.Text =
                selectedFlight.ArrivalTime.ToString("yyyy-MM-dd HH:mm");

            AircraftInput.Text = selectedFlight.AircraftRegistration;
            GateInput.Text = selectedFlight.Gate;

            for (int i = 0; i < StatusInput.Items.Count; i++)
            {
                if (StatusInput.Items[i] is ComboBoxItem item &&
                    item.Content?.ToString()?.Equals(
                        selectedFlight.Status,
                        StringComparison.OrdinalIgnoreCase) == true)
                {
                    StatusInput.SelectedIndex = i;
                    break;
                }
            }
        }

        private void SearchInput_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            if (FlightsDataGrid == null)
                return;

            try
            {
                using var db = new AirlineDbContext();

                string search = SearchInput.Text.Trim().ToLower();

                var query = db.Flights.AsNoTracking().AsQueryable();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    query = query.Where(f =>
                        f.FlightNumber.ToLower().Contains(search) ||
                        f.Origin.ToLower().Contains(search) ||
                        f.Destination.ToLower().Contains(search) ||
                        f.Status.ToLower().Contains(search) ||
                        f.AircraftRegistration.ToLower().Contains(search));
                }

                FlightsDataGrid.ItemsSource = query
                    .OrderBy(f => f.DepartureTime)
                    .ToList();
                UpdateEmptyState();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Search failed.\n\n{ex.Message}",
                    "Search Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void ClearForm_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
        }

        private void UpdateEmptyState()
        {
            if (FlightsDataGrid != null && FlightsEmptyState != null)
                FlightsEmptyState.Visibility = FlightsDataGrid.Items.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        private void ClearForm()
        {
            selectedFlight = null;

            FlightNumberInput.Clear();
            OriginInput.Clear();
            DestinationInput.Clear();
            DepartureInput.Clear();
            ArrivalInput.Clear();
            AircraftInput.Clear();
            GateInput.Clear();

            StatusInput.SelectedIndex = 0;
            FlightsDataGrid.SelectedItem = null;
        }
    }
}
