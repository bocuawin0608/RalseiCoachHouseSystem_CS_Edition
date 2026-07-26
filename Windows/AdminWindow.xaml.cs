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
        new StaffManagementWindow().ShowDialog();
    }

    private void MasterData_Click(object sender, RoutedEventArgs e)
    {
        new MasterDataWindow().ShowDialog();
    }

    private void StockReport_Click(object sender, RoutedEventArgs e)
    {
        new StockReportWindow().ShowDialog();
    }
}
