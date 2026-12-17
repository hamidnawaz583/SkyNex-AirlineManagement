
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using SkyNex.AirlineManagement.Data;
using SkyNex.AirlineManagement.Models;

namespace SkyNex.AirlineManagement.Views
{
    public partial class ScheduleView : UserControl
    {
        private Flight? selectedFlight;

        public ScheduleView()
        {
            InitializeComponent();
            LoadSchedules();
        }

        private void LoadSchedules()
        {
            try
            {
                using var db = new AirlineDbContext();

                var flights = db.Flights
                    .AsNoTracking()
                    .OrderBy(f => f.DepartureTime)
                    .ToList();

                ScheduleDataGrid.ItemsSource = flights;
                UpdateEmptyState();

                TotalSchedulesText.Text = flights.Count.ToString();

                UpcomingSchedulesText.Text = flights.Count(f =>
                    f.DepartureTime >= DateTime.Now &&
                    !f.Status.Equals("Cancelled",
                        StringComparison.OrdinalIgnoreCase)
                ).ToString();

                DelayedSchedulesText.Text = flights.Count(f =>
                    f.Status.Equals("Delayed",
                        StringComparison.OrdinalIgnoreCase)
                ).ToString();

                CancelledSchedulesText.Text = flights.Count(f =>
                    f.Status.Equals("Cancelled",
                        StringComparison.OrdinalIgnoreCase)
                ).ToString();
            }
            catch (Exception ex)
            {
                ShowError("Unable to load flight schedules.", ex);
            }
        }

        private bool ValidateForm(
            out DateTime departure,
            out DateTime arrival)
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

            if (!DateTime.TryParse(
                DepartureInput.Text, out departure))
            {
                MessageBox.Show(
                    "Enter a valid departure date and time.",
                    "Invalid Departure",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            if (!DateTime.TryParse(
                ArrivalInput.Text, out arrival))
            {
                MessageBox.Show(
                    "Enter a valid arrival date and time.",
                    "Invalid Arrival",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            if (arrival <= departure)
            {
                MessageBox.Show(
                    "Arrival must be later than departure.",
                    "Invalid Schedule",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            return true;
        }

        private void AddSchedule_Click(
            object sender, RoutedEventArgs e)
        {
            if (!ValidateForm(out DateTime departure,
                              out DateTime arrival))
                return;

            try
            {
                using var db = new AirlineDbContext();

                string number = FlightNumberInput.Text.Trim();

                bool exists = db.Flights.Any(f =>
                    f.FlightNumber == number);

                if (exists)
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
                    FlightNumber = number,
                    Origin = OriginInput.Text.Trim(),
                    Destination = DestinationInput.Text.Trim(),
                    DepartureTime = departure,
                    ArrivalTime = arrival,
                    AircraftRegistration = AircraftInput.Text.Trim(),
                    Status = "Scheduled"
                };

                db.Flights.Add(flight);
                db.SaveChanges();

                MessageBox.Show(
                    "Flight schedule created successfully.",
                    "SkyNex Scheduling",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                ClearForm();
                LoadSchedules();
            }
            catch (Exception ex)
            {
                ShowError("Unable to create schedule.", ex);
            }
        }

        private void UpdateSchedule_Click(
            object sender, RoutedEventArgs e)
        {
            if (selectedFlight == null)
            {
                MessageBox.Show(
                    "Select a flight from the timetable first.",
                    "Select Flight",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (!ValidateForm(out DateTime departure,
                              out DateTime arrival))
                return;

            try
            {
                using var db = new AirlineDbContext();

                var flight = db.Flights.Find(selectedFlight.FlightId);

                if (flight == null)
                {
                    MessageBox.Show("Flight record was not found.");
                    LoadSchedules();
                    return;
                }

                string number = FlightNumberInput.Text.Trim();

                bool duplicate = db.Flights.Any(f =>
                    f.FlightNumber == number &&
                    f.FlightId != flight.FlightId);

                if (duplicate)
                {
                    MessageBox.Show(
                        "Another flight already uses this number.",
                        "Duplicate Flight",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                flight.FlightNumber = number;
                flight.Origin = OriginInput.Text.Trim();
                flight.Destination = DestinationInput.Text.Trim();
                flight.DepartureTime = departure;
                flight.ArrivalTime = arrival;
                flight.AircraftRegistration = AircraftInput.Text.Trim();

                db.SaveChanges();

                MessageBox.Show(
                    "Schedule updated successfully.",
                    "SkyNex Scheduling",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                ClearForm();
                LoadSchedules();
            }
            catch (Exception ex)
            {
                ShowError("Unable to update schedule.", ex);
            }
        }

        private void DeleteSchedule_Click(
            object sender, RoutedEventArgs e)
        {
            if (selectedFlight == null)
            {
                MessageBox.Show(
                    "Select a flight to delete.",
                    "Select Flight",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var result = MessageBox.Show(
                $"Delete schedule for {selectedFlight.FlightNumber}?",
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
                LoadSchedules();
            }
            catch (Exception ex)
            {
                ShowError("Unable to delete schedule.", ex);
            }
        }

        private void ScheduleDataGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            selectedFlight = ScheduleDataGrid.SelectedItem as Flight;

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
        }

        private void SearchInput_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            if (ScheduleDataGrid == null)
                return;

            try
            {
                using var db = new AirlineDbContext();

                string search = SearchInput.Text.Trim().ToLower();

                var query = db.Flights
                    .AsNoTracking()
                    .AsQueryable();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    query = query.Where(f =>
                        f.FlightNumber.ToLower().Contains(search) ||
                        f.Origin.ToLower().Contains(search) ||
                        f.Destination.ToLower().Contains(search) ||
                        f.AircraftRegistration.ToLower().Contains(search) ||
                        f.Status.ToLower().Contains(search));
                }

                ScheduleDataGrid.ItemsSource = query
                    .OrderBy(f => f.DepartureTime)
                    .ToList();
                UpdateEmptyState();
            }
            catch (Exception ex)
            {
                ShowError("Schedule search failed.", ex);
            }
        }

        private void ClearForm_Click(
            object sender, RoutedEventArgs e)
        {
            ClearForm();
        }

        private void UpdateEmptyState()
        {
            if (ScheduleDataGrid != null && ScheduleEmptyState != null)
                ScheduleEmptyState.Visibility = ScheduleDataGrid.Items.Count == 0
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

            ScheduleDataGrid.SelectedItem = null;
        }

        private void ShowError(string message, Exception ex)
        {
            MessageBox.Show(
                $"{message}\n\n{ex.Message}",
                "SkyNex Scheduling",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
