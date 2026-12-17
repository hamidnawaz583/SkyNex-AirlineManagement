using System.Windows.Controls;

namespace SkyNex.AirlineManagement.Services
{
    public class NavigationService
    {
        public event Action<UserControl>? NavigationChanged;

        public void Navigate(UserControl view)
        {
            NavigationChanged?.Invoke(view);
        }
    }
}
