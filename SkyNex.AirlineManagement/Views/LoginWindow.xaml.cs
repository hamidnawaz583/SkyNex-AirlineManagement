using System.Windows;
using SkyNex.AirlineManagement.Models;
using SkyNex.AirlineManagement.Services;

namespace SkyNex.AirlineManagement.Views;

public partial class LoginWindow : Window
{
    public User? AuthenticatedUser { get; private set; }

    public LoginWindow()
    {
        InitializeComponent();
        if (AuthenticationService.HasAdministrator())
            AdminSetupTab.Visibility = Visibility.Collapsed;
        else
        {
            SignInTab.Visibility = Visibility.Collapsed;
            StaffTab.Visibility = Visibility.Collapsed;
            AuthTabs.SelectedItem = AdminSetupTab;
        }

        GoogleButton.Content = GoogleSignInService.IsConfigured
            ? "Continue with Google"
            : "Continue with Google (setup required)";
    }

    private void SignIn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            AuthenticatedUser = AuthenticationService.SignIn(
                LoginEmailInput.Text, LoginPasswordInput.Password);
            if (AuthenticatedUser == null)
            {
                LoginStatusText.Text = "Email or password is incorrect, or the account is inactive.";
                return;
            }
            DialogResult = true;
        }
        catch (Exception ex)
        {
            LoginStatusText.Text = ex.Message;
        }
    }

    private void CreateStaff_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            AuthenticatedUser = AuthenticationService.CreateStaffAccount(
                StaffNameInput.Text, StaffEmailInput.Text, StaffPasswordInput.Password);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            StaffStatusText.Text = ex.Message;
        }
    }

    private void CreateAdmin_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            AuthenticatedUser = AuthenticationService.CreateInitialAdministrator(
                AdminNameInput.Text, AdminEmailInput.Text, AdminPasswordInput.Password);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            AdminStatusText.Text = ex.Message;
        }
    }

    private async void GoogleSignIn_Click(object sender, RoutedEventArgs e)
    {
        GoogleButton.IsEnabled = false;
        LoginStatusText.Foreground = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromRgb(40, 118, 210));
        LoginStatusText.Text = "Waiting for Google sign-in in your browser…";
        try
        {
            var googleUser = await GoogleSignInService.SignInAsync();
            AuthenticatedUser = AuthenticationService.SignInWithGoogle(
                googleUser.Email, googleUser.FullName, googleUser.Subject);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            LoginStatusText.Foreground = System.Windows.Media.Brushes.Firebrick;
            LoginStatusText.Text = ex.Message;
        }
        finally
        {
            if (IsVisible)
                GoogleButton.IsEnabled = true;
        }
    }
}
