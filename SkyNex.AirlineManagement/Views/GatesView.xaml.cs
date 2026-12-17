
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SkyNex.AirlineManagement.Views
{
    public partial class GatesView : UserControl
    {
        private readonly ObservableCollection<GateRecord> _gates = new();

        public GatesView()
        {
            InitializeComponent();

            LoadSampleGates();
            RefreshGates();
        }

        private void LoadSampleGates()
        {
            _gates.Add(new GateRecord { GateNumber = "G01", Terminal = "Terminal A", Status = "Available" });
            _gates.Add(new GateRecord { GateNumber = "G02", Terminal = "Terminal A", Status = "Occupied" });
            _gates.Add(new GateRecord { GateNumber = "G03", Terminal = "Terminal A", Status = "Available" });
            _gates.Add(new GateRecord { GateNumber = "G04", Terminal = "Terminal B", Status = "Maintenance" });
            _gates.Add(new GateRecord { GateNumber = "G05", Terminal = "Terminal B", Status = "Available" });
            _gates.Add(new GateRecord { GateNumber = "G06", Terminal = "Terminal B", Status = "Occupied" });
            _gates.Add(new GateRecord { GateNumber = "G07", Terminal = "Terminal C", Status = "Available" });
            _gates.Add(new GateRecord { GateNumber = "G08", Terminal = "Terminal C", Status = "Closed" });
        }

        private void RefreshGates()
        {
            string search = SearchInput?.Text?.Trim() ?? "";

            var filtered = _gates.Where(g =>
                g.GateNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                g.Terminal.Contains(search, StringComparison.OrdinalIgnoreCase))
                .ToList();

            GatesDataGrid.ItemsSource = filtered;

            GateOverviewPanel.ItemsSource = _gates.Select(g => new
            {
                g.GateNumber,
                g.Terminal,
                g.Status,
                StatusColor = GetStatusColor(g.Status)
            }).ToList();

            TotalGatesText.Text = _gates.Count.ToString();

            AvailableGatesText.Text = _gates.Count(g => g.Status == "Available").ToString();

            OccupiedGatesText.Text = _gates.Count(g => g.Status == "Occupied").ToString();

            MaintenanceGatesText.Text = _gates.Count(g => g.Status == "Maintenance").ToString();
        }

        private Brush GetStatusColor(string status)
        {
            return status switch
            {
                "Available" => Brushes.ForestGreen,
                "Occupied" => Brushes.SteelBlue,
                "Maintenance" => Brushes.DarkGoldenrod,
                "Closed" => Brushes.Firebrick,
                _ => Brushes.SlateGray
            };
        }

        private void AddGate_Click(object sender, RoutedEventArgs e)
        {
            string gateNumber = GateNumberInput.Text.Trim();
            string terminal = (TerminalInput.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
            string status = (StatusInput.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";

            if (string.IsNullOrWhiteSpace(gateNumber))
            {
                ShowMessage("Enter a gate number.", true);
                return;
            }

            if (_gates.Any(g => g.GateNumber.Equals(gateNumber, StringComparison.OrdinalIgnoreCase)))
            {
                ShowMessage("This gate already exists.", true);
                return;
            }

            _gates.Add(new GateRecord
            {
                GateNumber = gateNumber,
                Terminal = terminal,
                Status = status
            });

            RefreshGates();
            ClearForm();
            ShowMessage("Gate added successfully.", false);
        }

        private void UpdateGate_Click(object sender, RoutedEventArgs e)
        {
            if (GatesDataGrid.SelectedItem is not GateRecord selected)
            {
                ShowMessage("Select a gate first.", true);
                return;
            }

            string gateNumber = GateNumberInput.Text.Trim();
            string terminal = (TerminalInput.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
            string status = (StatusInput.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";

            if (string.IsNullOrWhiteSpace(gateNumber))
            {
                ShowMessage("Enter a gate number.", true);
                return;
            }

            if (_gates.Any(g =>
                g != selected &&
                g.GateNumber.Equals(gateNumber, StringComparison.OrdinalIgnoreCase)))
            {
                ShowMessage("Another gate already uses this number.", true);
                return;
            }

            selected.GateNumber = gateNumber;
            selected.Terminal = terminal;
            selected.Status = status;

            RefreshGates();
            ShowMessage("Gate updated successfully.", false);
        }

        private void DeleteGate_Click(object sender, RoutedEventArgs e)
        {
            if (GatesDataGrid.SelectedItem is not GateRecord selected)
            {
                ShowMessage("Select a gate to delete.", true);
                return;
            }

            var result = MessageBox.Show(
                $"Delete gate {selected.GateNumber}?",
                "Confirm Deletion",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            _gates.Remove(selected);

            RefreshGates();
            ClearForm();
            ShowMessage("Gate deleted successfully.", false);
        }

        private void GatesDataGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (GatesDataGrid.SelectedItem is not GateRecord selected)
                return;

            GateNumberInput.Text = selected.GateNumber;

            SelectComboItem(TerminalInput, selected.Terminal);
            SelectComboItem(StatusInput, selected.Status);
        }

        private void SelectComboItem(ComboBox comboBox, string value)
        {
            foreach (ComboBoxItem item in comboBox.Items)
            {
                if (item.Content?.ToString() == value)
                {
                    comboBox.SelectedItem = item;
                    return;
                }
            }
        }

        private void SearchInput_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            RefreshGates();
        }

        private void ClearForm_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
        }

        private void ClearForm()
        {
            GateNumberInput.Clear();
            TerminalInput.SelectedIndex = 0;
            StatusInput.SelectedIndex = 0;
            GatesDataGrid.SelectedItem = null;
            FormMessage.Text = "";
        }

        private void ShowMessage(string message, bool isError)
        {
            FormMessage.Text = message;
            FormMessage.Foreground = isError
                ? Brushes.Firebrick
                : Brushes.ForestGreen;
        }
    }

    public class GateRecord
    {
        public string GateNumber { get; set; } = "";
        public string Terminal { get; set; } = "";
        public string Status { get; set; } = "Available";
    }
}
