using System.Windows;

namespace RalseiWarehouse.Windows;

public partial class WorkerWindow : Window
{
    public WorkerWindow()
    {
        InitializeComponent();
    }

    private void MyTasks_Click(object sender, RoutedEventArgs e)
    {
        new MyTasksWindow().ShowDialog();
    }
}
