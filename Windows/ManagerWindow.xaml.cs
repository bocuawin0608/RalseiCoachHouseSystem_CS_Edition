using System.Windows;

namespace RalseiWarehouse.Windows;

public partial class ManagerWindow : Window
{
    public ManagerWindow()
    {
        InitializeComponent();
    }

    private void Orders_Click(object sender, RoutedEventArgs e)
    {
        new OrderListWindow().ShowDialog();
    }

    private void WorkAssignments_Click(object sender, RoutedEventArgs e)
    {
        new WorkAssignmentListWindow().ShowDialog();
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
