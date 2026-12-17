
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using SkyNex.AirlineManagement.Data;
using SkyNex.AirlineManagement.Models;

namespace SkyNex.AirlineManagement.Views
{
    public partial class FleetView : UserControl
    {
        private Aircraft? selectedAircraft;

        public FleetView()
        {
            InitializeComponent();
            LoadAircraft();
        }

        private void LoadAircraft()
        {
            try
            {
                using var db = new AirlineDbContext();

                var aircraft = db.Aircraft
                    .AsNoTracking()
                    .OrderBy(a => a.Registration)
                    .ToList();

                AircraftDataGrid.ItemsSource = aircraft;
                UpdateEmptyState();

                TotalAircraftText.Text = aircraft.Count.ToString();

                AvailableAircraftText.Text = aircraft.Count(a =>
                    a.Status.Equals(
                        "Available",
                        StringComparison.OrdinalIgnoreCase)
                ).ToString();

                MaintenanceAircraftText.Text = aircraft.Count(a =>
                    a.Status.Equals(
                        "Maintenance",
                        StringComparison.OrdinalIgnoreCase)
                ).ToString();
            }
            catch (Exception ex)
            {
                ShowError("Unable to load aircraft records.", ex);
            }
        }

        private bool ValidateForm(out int capacity)
        {
            capacity = 0;

            if (string.IsNullOrWhiteSpace(RegistrationInput.Text) ||
                string.IsNullOrWhiteSpace(ModelInput.Text) ||
                string.IsNullOrWhiteSpace(ManufacturerInput.Text))
            {
                MessageBox.Show(
                    "Registration, model and manufacturer are required.",
                    "Validation",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            if (!int.TryParse(CapacityInput.Text, out capacity) ||
                capacity <= 0)
            {
                MessageBox.Show(
                    "Please enter a valid seating capacity greater than zero.",
                    "Invalid Capacity",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            return true;
        }

        private string GetSelectedStatus()
        {
            return (StatusInput.SelectedItem as ComboBoxItem)?
                .Content?.ToString() ?? "Available";
        }

        private void AddAircraft_Click(
            object sender, RoutedEventArgs e)
        {
            if (!ValidateForm(out int capacity))
                return;

            try
            {
                using var db = new AirlineDbContext();

                string registration = RegistrationInput.Text.Trim();

                bool exists = db.Aircraft.Any(a =>
                    a.Registration == registration);

                if (exists)
                {
                    MessageBox.Show(
                        "An aircraft with this registration already exists.",
                        "Duplicate Registration",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                var aircraft = new Aircraft
                {
                    Registration = registration,
                    Model = ModelInput.Text.Trim(),
                    Manufacturer = ManufacturerInput.Text.Trim(),
                    Capacity = capacity,
                    Status = GetSelectedStatus()
                };

                db.Aircraft.Add(aircraft);
                db.SaveChanges();

                MessageBox.Show(
                    "Aircraft successfully added to the fleet.",
                    "SkyNex Fleet Management",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                ClearForm();
                LoadAircraft();
            }
            catch (Exception ex)
            {
                ShowError("Unable to add aircraft.", ex);
            }
        }

        private void UpdateAircraft_Click(
            object sender, RoutedEventArgs e)
        {
            if (selectedAircraft == null)
            {
                MessageBox.Show(
                    "Please select an aircraft from the table first.",
                    "Select Aircraft",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (!ValidateForm(out int capacity))
                return;

            try
            {
                using var db = new AirlineDbContext();

                var aircraft = db.Aircraft.Find(selectedAircraft.Id);

                if (aircraft == null)
                {
                    MessageBox.Show("Aircraft record was not found.");
                    LoadAircraft();
                    return;
                }

                string registration = RegistrationInput.Text.Trim();

                bool duplicate = db.Aircraft.Any(a =>
                    a.Registration == registration &&
                    a.Id != aircraft.Id);

                if (duplicate)
                {
                    MessageBox.Show(
                        "Another aircraft already uses this registration.",
                        "Duplicate Registration",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                aircraft.Registration = registration;
                aircraft.Model = ModelInput.Text.Trim();
                aircraft.Manufacturer = ManufacturerInput.Text.Trim();
                aircraft.Capacity = capacity;
                aircraft.Status = GetSelectedStatus();

                db.SaveChanges();

                MessageBox.Show(
                    "Aircraft information updated successfully.",
                    "SkyNex Fleet Management",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                ClearForm();
                LoadAircraft();
            }
            catch (Exception ex)
            {
                ShowError("Unable to update aircraft.", ex);
            }
        }

        private void DeleteAircraft_Click(
            object sender, RoutedEventArgs e)
        {
            if (selectedAircraft == null)
            {
                MessageBox.Show(
                    "Please select an aircraft to delete.",
                    "Select Aircraft",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var result = MessageBox.Show(
                $"Delete aircraft {selectedAircraft.Registration}?",
                "Confirm Deletion",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using var db = new AirlineDbContext();

                var aircraft = db.Aircraft.Find(selectedAircraft.Id);

                if (aircraft != null)
                {
                    db.Aircraft.Remove(aircraft);
                    db.SaveChanges();
                }

                ClearForm();
                LoadAircraft();
            }
            catch (Exception ex)
            {
                ShowError("Unable to delete aircraft.", ex);
            }
        }

        private void AircraftDataGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            selectedAircraft = AircraftDataGrid.SelectedItem as Aircraft;

            if (selectedAircraft == null)
                return;

            RegistrationInput.Text = selectedAircraft.Registration;
            ModelInput.Text = selectedAircraft.Model;
            ManufacturerInput.Text = selectedAircraft.Manufacturer;
            CapacityInput.Text = selectedAircraft.Capacity.ToString();

            for (int i = 0; i < StatusInput.Items.Count; i++)
            {
                if (StatusInput.Items[i] is ComboBoxItem item &&
                    item.Content?.ToString()?.Equals(
                        selectedAircraft.Status,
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
            if (AircraftDataGrid == null)
                return;

            try
            {
                using var db = new AirlineDbContext();

                string search = SearchInput.Text.Trim().ToLower();

                var query = db.Aircraft
                    .AsNoTracking()
                    .AsQueryable();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    query = query.Where(a =>
                        a.Registration.ToLower().Contains(search) ||
                        a.Model.ToLower().Contains(search) ||
                        a.Manufacturer.ToLower().Contains(search) ||
                        a.Status.ToLower().Contains(search));
                }

                AircraftDataGrid.ItemsSource = query
                    .OrderBy(a => a.Registration)
                    .ToList();
                UpdateEmptyState();
            }
            catch (Exception ex)
            {
                ShowError("Aircraft search failed.", ex);
            }
        }

        private void ClearForm_Click(
            object sender, RoutedEventArgs e)
        {
            ClearForm();
        }

        private void UpdateEmptyState()
        {
            if (AircraftDataGrid != null && AircraftEmptyState != null)
                AircraftEmptyState.Visibility = AircraftDataGrid.Items.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        private void ClearForm()
        {
            selectedAircraft = null;

            RegistrationInput.Clear();
            ModelInput.Clear();
            ManufacturerInput.Clear();
            CapacityInput.Clear();

            StatusInput.SelectedIndex = 0;
            AircraftDataGrid.SelectedItem = null;
        }

        private void ShowError(string message, Exception ex)
        {
            MessageBox.Show(
                $"{message}\n\n{ex.Message}",
                "SkyNex Fleet Management",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
