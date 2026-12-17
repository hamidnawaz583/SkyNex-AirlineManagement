
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using SkyNex.AirlineManagement.Data;
using SkyNex.AirlineManagement.Models;
using SkyNex.AirlineManagement.Services;

namespace SkyNex.AirlineManagement.Views
{
    public partial class AdminView : UserControl
    {
        private User? _selectedUser;
        private readonly User _currentUser;

        public AdminView(User currentUser)
        {
            if (!string.Equals(currentUser.Role, "Administrator", StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("Administrator access is required to manage accounts.");

            InitializeComponent();
            _currentUser = currentUser;

            DatabasePathText.Text = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "skynex.db");

            LoadAdminData();
        }

        private void LoadAdminData()
        {
            try
            {
                using var db = new AirlineDbContext();

                var users = db.Users
                    .AsNoTracking()
                    .OrderBy(u => u.FullName)
                    .ToList();

                TotalUsersText.Text = users.Count.ToString();

                ActiveUsersText.Text =
                    users.Count(u => u.IsActive).ToString();

                InactiveUsersText.Text =
                    users.Count(u => !u.IsActive).ToString();

                AircraftCountText.Text =
                    db.Aircraft.Count().ToString();

                ApplySearch(users);
            }
            catch (Exception ex)
            {
                ShowError("Unable to load administration data", ex);
            }
        }

        private void ApplySearch()
        {
            try
            {
                using var db = new AirlineDbContext();

                var users = db.Users
                    .AsNoTracking()
                    .OrderBy(u => u.FullName)
                    .ToList();

                ApplySearch(users);
            }
            catch (Exception ex)
            {
                ShowError("Unable to search users", ex);
            }
        }

        private void ApplySearch(System.Collections.Generic.List<User> users)
        {
            string search = SearchInput.Text?.Trim() ?? "";

            var filtered = users.Where(u =>
                string.IsNullOrWhiteSpace(search) ||
                (u.FullName?.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase) ?? false) ||
                (u.Email?.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase) ?? false)
            ).ToList();

            UsersDataGrid.ItemsSource = filtered;

            EmptyUsersText.Visibility =
                filtered.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        private bool ValidateForm(bool requirePassword = false)
        {
            if (string.IsNullOrWhiteSpace(FullNameInput.Text))
            {
                ShowValidation("Enter the user's full name.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(EmailInput.Text))
            {
                ShowValidation("Enter an email address.");
                return false;
            }

            if (!EmailInput.Text.Contains('@') ||
                !EmailInput.Text.Contains('.'))
            {
                ShowValidation("Enter a valid email address.");
                return false;
            }

            if ((requirePassword || !string.IsNullOrEmpty(PasswordInput.Password)) &&
                PasswordInput.Password.Length < 10)
            {
                ShowValidation("Use a password with at least 10 characters.");
                return false;
            }

            return true;
        }

        private string GetSelectedRole()
        {
            return (RoleInput.SelectedItem as ComboBoxItem)
                ?.Content?.ToString() ?? "Staff";
        }

        private bool GetActiveStatus()
        {
            return (AccountStatusInput.SelectedItem as ComboBoxItem)
                ?.Content?.ToString() == "Active";
        }

        private void AddUser_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateForm(requirePassword: true))
                return;

            string email = EmailInput.Text.Trim().ToLowerInvariant();

            try
            {
                using var db = new AirlineDbContext();

                bool duplicate = db.Users.Any(u =>
                    u.Email.ToLower() == email.ToLower());

                if (duplicate)
                {
                    ShowValidation("A user with this email already exists.");
                    return;
                }

                var user = new User
                {
                    FullName = FullNameInput.Text.Trim(),
                    Email = email,
                    Role = GetSelectedRole(),
                    PasswordHash = AuthenticationService.HashPassword(PasswordInput.Password),
                    AuthProvider = "Local",
                    IsActive = GetActiveStatus()
                };

                db.Users.Add(user);
                db.SaveChanges();

                ClearForm();
                LoadAdminData();

                MessageBox.Show(
                    "User profile created successfully.",
                    "SkyNex Administration",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                ShowError("Unable to create user", ex);
            }
        }

        private void UpdateUser_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedUser == null)
            {
                ShowValidation("Select a user from the directory first.");
                return;
            }

            if (!ValidateForm())
                return;

            string email = EmailInput.Text.Trim().ToLowerInvariant();

            try
            {
                using var db = new AirlineDbContext();

                bool duplicate = db.Users.Any(u =>
                    u.Id != _selectedUser.Id &&
                    u.Email.ToLower() == email.ToLower());

                if (duplicate)
                {
                    ShowValidation("Another user already uses this email.");
                    return;
                }

                var user = db.Users.FirstOrDefault(
                    u => u.Id == _selectedUser.Id);

                if (user == null)
                {
                    ShowValidation("The selected user no longer exists.");
                    LoadAdminData();
                    return;
                }

                string newRole = GetSelectedRole();
                bool newActive = GetActiveStatus();
                if (user.Id == _currentUser.Id &&
                    (newRole != "Administrator" || !newActive))
                {
                    ShowValidation("You cannot remove administrator access or deactivate your own signed-in account.");
                    return;
                }
                if (user.Role == "Administrator" && user.IsActive &&
                    (newRole != "Administrator" || !newActive) &&
                    db.Users.Count(candidate => candidate.Role == "Administrator" && candidate.IsActive) <= 1)
                {
                    ShowValidation("Keep at least one active administrator in the system.");
                    return;
                }

                user.FullName = FullNameInput.Text.Trim();
                user.Email = email;
                user.Role = newRole;
                user.IsActive = newActive;
                if (!string.IsNullOrEmpty(PasswordInput.Password))
                {
                    user.PasswordHash = AuthenticationService.HashPassword(PasswordInput.Password);
                    user.AuthProvider = string.IsNullOrWhiteSpace(user.GoogleSubject)
                        ? "Local"
                        : "Local + Google";
                }

                db.SaveChanges();

                _selectedUser = null;
                ClearForm();
                LoadAdminData();

                MessageBox.Show(
                    "User account updated successfully.",
                    "SkyNex Administration",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                ShowError("Unable to update user", ex);
            }
        }

        private void DeleteUser_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedUser == null)
            {
                ShowValidation("Select a user to delete.");
                return;
            }

            if (_selectedUser.Id == _currentUser.Id)
            {
                ShowValidation("You cannot delete your own signed-in account.");
                return;
            }

            var confirmation = MessageBox.Show(
                $"Permanently delete the account for {_selectedUser.FullName}?",
                "Confirm User Deletion",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirmation != MessageBoxResult.Yes)
                return;

            try
            {
                using var db = new AirlineDbContext();

                var user = db.Users.FirstOrDefault(
                    u => u.Id == _selectedUser.Id);

                if (user != null)
                {
                    if (user.Role == "Administrator" && user.IsActive &&
                        db.Users.Count(candidate => candidate.Role == "Administrator" && candidate.IsActive) <= 1)
                    {
                        ShowValidation("Keep at least one active administrator in the system.");
                        return;
                    }
                    db.Users.Remove(user);
                    db.SaveChanges();
                }

                _selectedUser = null;
                ClearForm();
                LoadAdminData();
            }
            catch (Exception ex)
            {
                ShowError("Unable to delete user", ex);
            }
        }

        private void UsersDataGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            _selectedUser = UsersDataGrid.SelectedItem as User;

            if (_selectedUser == null)
                return;

            FullNameInput.Text = _selectedUser.FullName;
            EmailInput.Text = _selectedUser.Email;

            SelectComboItem(RoleInput, _selectedUser.Role);

            AccountStatusInput.SelectedIndex =
                _selectedUser.IsActive ? 0 : 1;
        }

        private void SelectComboItem(ComboBox comboBox, string? value)
        {
            foreach (ComboBoxItem item in comboBox.Items)
            {
                if (string.Equals(
                    item.Content?.ToString(),
                    value,
                    StringComparison.OrdinalIgnoreCase))
                {
                    comboBox.SelectedItem = item;
                    return;
                }
            }
        }

        private void SearchInput_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            if (IsInitialized)
                ApplySearch();
        }

        private void ClearForm_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
        }

        private void ClearForm()
        {
            _selectedUser = null;

            UsersDataGrid.SelectedItem = null;

            FullNameInput.Clear();
            EmailInput.Clear();
            PasswordInput.Clear();

            RoleInput.SelectedIndex = 2;
            AccountStatusInput.SelectedIndex = 0;
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadAdminData();

            MessageBox.Show(
                "Administration information refreshed.",
                "SkyNex Administration",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void ShowValidation(string message)
        {
            MessageBox.Show(
                message,
                "SkyNex Administration",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        private void ShowError(string message, Exception ex)
        {
            MessageBox.Show(
                $"{message}.\n\n{ex.Message}",
                "SkyNex Administration",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
