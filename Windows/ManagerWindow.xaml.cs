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
        MessageBox.Show("Orders module — coming soon.", "Manager");
    }

    private void WorkAssignments_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Work Assignments module — coming soon.", "Manager");
    }

    private void MasterData_Click(object sender, RoutedEventArgs e)
    {
        new MasterDataWindow().ShowDialog();
    }
}
