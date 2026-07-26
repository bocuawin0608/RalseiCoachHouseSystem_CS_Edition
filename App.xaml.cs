using System.Windows;
using RalseiWarehouse.Windows;

namespace RalseiWarehouse;

public partial class App : Application
{
    private void Application_Startup(object sender, StartupEventArgs e)
    {
        var login = new LoginWindow();
        login.Show();
    }
}
