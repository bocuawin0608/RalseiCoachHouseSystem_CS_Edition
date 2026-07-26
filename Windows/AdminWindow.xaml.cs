using System.Windows;

namespace RalseiWarehouse.Windows;

public partial class AdminWindow : Window
{
    public AdminWindow()
    {
        InitializeComponent();
    }

    private void StaffManagement_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Staff Management module — coming soon.", "Admin");
    }

    private void MasterData_Click(object sender, RoutedEventArgs e)
    {
        new MasterDataWindow().ShowDialog();
    }
}
