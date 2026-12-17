using System.Windows;
using SkyNex.AirlineManagement.Data;
using SkyNex.AirlineManagement.Views;

namespace SkyNex.AirlineManagement
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            try
            {
                DatabaseInitializer.Initialize();
                ShowLoginAndMainWindow();
            }
            catch (Exception ex)
            {
                MessageBox.Show("SkyNex could not start.\n\n" + ex.Message,
                    "Startup Error", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
            }
        }

        internal void SignOut()
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            if (MainWindow != null)
                MainWindow.Close();
            ShowLoginAndMainWindow();
        }

        private void ShowLoginAndMainWindow()
        {
            var login = new LoginWindow();
            bool? accepted = login.ShowDialog();
            if (accepted != true || login.AuthenticatedUser == null)
            {
                Shutdown();
                return;
            }

            var main = new MainWindow(login.AuthenticatedUser);
            MainWindow = main;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            main.Show();
        }
    }
}
