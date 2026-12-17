
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using SkyNex.AirlineManagement.Data;
using SkyNex.AirlineManagement.Models;

namespace SkyNex.AirlineManagement.Views
{
    public partial class AlertsView : UserControl
    {
        private Alert? _selectedAlert;

        public AlertsView()
        {
            InitializeComponent();
            LoadAlerts();
        }

        private void LoadAlerts()
        {
            try
            {
                using var db = new AirlineDbContext();

                var alerts = db.Alerts
                    .AsNoTracking()
                    .OrderByDescending(a => a.CreatedAt)
                    .ToList();

                TotalAlertsText.Text = alerts.Count.ToString();

                CriticalAlertsText.Text = alerts.Count(a =>
                    string.Equals(
                        a.Severity,
                        "Critical",
                        StringComparison.OrdinalIgnoreCase
                    )).ToString();

                UnresolvedAlertsText.Text =
                    alerts.Count(a => !a.IsResolved).ToString();

                ResolvedAlertsText.Text =
                    alerts.Count(a => a.IsResolved).ToString();

                ApplyFilters(alerts);
            }
            catch (Exception ex)
            {
                ShowError("Unable to load alerts", ex);
            }
        }

        private void ApplyFilters()
        {
            try
            {
                using var db = new AirlineDbContext();

                var alerts = db.Alerts
                    .AsNoTracking()
                    .OrderByDescending(a => a.CreatedAt)
                    .ToList();

                ApplyFilters(alerts);
            }
            catch (Exception ex)
            {
                ShowError("Unable to filter alerts", ex);
            }
        }

        private void ApplyFilters(System.Collections.Generic.List<Alert> alerts)
        {
            string searchText = SearchInput.Text?.Trim() ?? "";

            string selectedSeverity =
                (FilterSeverityInput.SelectedItem as ComboBoxItem)?.Content?.ToString()
                ?? "All Severities";

            var filteredAlerts = alerts.Where(a =>
            {
                bool matchesSearch =
                    string.IsNullOrWhiteSpace(searchText) ||
                    (a.Message?.Contains(
                        searchText,
                        StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (a.Severity?.Contains(
                        searchText,
                        StringComparison.OrdinalIgnoreCase) ?? false);

                bool matchesSeverity =
                    selectedSeverity == "All Severities" ||
                    string.Equals(
                        a.Severity,
                        selectedSeverity,
                        StringComparison.OrdinalIgnoreCase);

                return matchesSearch && matchesSeverity;
            }).ToList();

            AlertsDataGrid.ItemsSource = filteredAlerts;

            EmptyAlertsText.Visibility =
                filteredAlerts.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        private void AddAlert_Click(object sender, RoutedEventArgs e)
        {
            string message = MessageInput.Text.Trim();

            if (string.IsNullOrWhiteSpace(message))
            {
                MessageBox.Show(
                    "Please enter an alert message.",
                    "Validation",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            string severity =
                (SeverityInput.SelectedItem as ComboBoxItem)?.Content?.ToString()
                ?? "Medium";

            try
            {
                using var db = new AirlineDbContext();

                var alert = new Alert
                {
                    Severity = severity,
                    Message = message,
                    CreatedAt = DateTime.Now,
                    IsResolved = false
                };

                db.Alerts.Add(alert);
                db.SaveChanges();

                ClearForm();
                LoadAlerts();

                MessageBox.Show(
                    "The operational alert has been created.",
                    "SkyNex Operations",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                ShowError("Unable to create alert", ex);
            }
        }

        private void ResolveAlert_Click(object sender, RoutedEventArgs e)
        {
            UpdateAlertResolution(true);
        }

        private void ReopenAlert_Click(object sender, RoutedEventArgs e)
        {
            UpdateAlertResolution(false);
        }

        private void UpdateAlertResolution(bool isResolved)
        {
            if (_selectedAlert == null)
            {
                MessageBox.Show(
                    "Please select an alert first.",
                    "No Alert Selected",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                using var db = new AirlineDbContext();

                var alert = db.Alerts.FirstOrDefault(
                    a => a.Id == _selectedAlert.Id);

                if (alert == null)
                {
                    MessageBox.Show(
                        "The selected alert could not be found.",
                        "SkyNex Operations",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    LoadAlerts();
                    return;
                }

                alert.IsResolved = isResolved;
                db.SaveChanges();

                _selectedAlert = null;
                LoadAlerts();
            }
            catch (Exception ex)
            {
                ShowError("Unable to update alert status", ex);
            }
        }

        private void DeleteAlert_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedAlert == null)
            {
                MessageBox.Show(
                    "Please select an alert to delete.",
                    "No Alert Selected",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show(
                "Are you sure you want to permanently delete this alert?",
                "Confirm Deletion",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using var db = new AirlineDbContext();

                var alert = db.Alerts.FirstOrDefault(
                    a => a.Id == _selectedAlert.Id);

                if (alert != null)
                {
                    db.Alerts.Remove(alert);
                    db.SaveChanges();
                }

                _selectedAlert = null;
                LoadAlerts();
            }
            catch (Exception ex)
            {
                ShowError("Unable to delete alert", ex);
            }
        }

        private void AlertsDataGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            _selectedAlert = AlertsDataGrid.SelectedItem as Alert;
        }

        private void SearchInput_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            if (IsInitialized)
                ApplyFilters();
        }

        private void FilterSeverityInput_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (IsInitialized)
                ApplyFilters();
        }

        private void ClearForm_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
        }

        private void ClearForm()
        {
            MessageInput.Clear();
            SeverityInput.SelectedIndex = 2;
        }

        private void ShowError(string message, Exception ex)
        {
            MessageBox.Show(
                $"{message}.\n\n{ex.Message}",
                "SkyNex Operations",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
