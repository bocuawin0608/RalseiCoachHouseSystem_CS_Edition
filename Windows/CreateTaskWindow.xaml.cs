using System.Windows;
using System.Windows.Controls;
using RalseiWarehouse.Data;
using RalseiWarehouse.Models;

namespace RalseiWarehouse.Windows;

public partial class CreateTaskWindow : Window
{
    private readonly int _orderId;
    private readonly string _orderType;

    public CreateTaskWindow(int orderId, string orderType)
    {
        InitializeComponent();
        _orderId = orderId;
        _orderType = orderType;
        OrderIdLabel.Text = $"#{orderId} ({orderType})";

        LoadStaff();
        LoadLocations();

        TaskTypeCombo.SelectionChanged += TaskTypeCombo_SelectionChanged;

        // Auto-suggest task type based on order type
        foreach (ComboBoxItem item in TaskTypeCombo.Items)
        {
            if (item.Content.ToString() == (orderType == "Purchase" ? "Receiving" : "Picking"))
            {
                TaskTypeCombo.SelectedItem = item;
                break;
            }
        }

        DueDatePicker.SelectedDate = DateTime.Now.AddDays(1);
    }

    private void LoadStaff()
    {
        using var ctx = new WarehouseContext();
        StaffCombo.ItemsSource = ctx.Staff
            .Where(s => s.Role == "Worker" && s.Status == "Active")
            .OrderBy(s => s.FullName)
            .ToList();
        if (StaffCombo.Items.Count > 0) StaffCombo.SelectedIndex = 0;
    }

    private void LoadLocations(List<int>? productIds = null)
    {
        using var ctx = new WarehouseContext();

        if (productIds != null && productIds.Count > 0)
        {
            var locationIds = ctx.StockTransactions
                .Where(st => productIds.Contains(st.ProductId))
                .GroupBy(st => st.LocationId)
                .Where(g => g.Sum(st => st.Quantity) > 0)
                .Select(g => g.Key)
                .ToList();

            LocationCombo.ItemsSource = ctx.Locations
                .Where(l => locationIds.Contains(l.LocationId))
                .OrderBy(l => l.Code)
                .ToList();
        }
        else
        {
            LocationCombo.ItemsSource = ctx.Locations.OrderBy(l => l.Code).ToList();
        }

        if (LocationCombo.Items.Count > 0) LocationCombo.SelectedIndex = 0;
    }

    private void TaskTypeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var taskType = ((ComboBoxItem)TaskTypeCombo.SelectedItem).Content.ToString();

        if (taskType == "Picking" && _orderType == "Sales")
        {
            using var ctx = new WarehouseContext();
            var productIds = ctx.OrderDetails
                .Where(od => od.OrderId == _orderId)
                .Select(od => od.ProductId)
                .ToList();

            if (productIds.Count > 0)
            {
                LoadLocations(productIds);
                return;
            }
        }

        LoadLocations();
    }

    private void CreateBtn_Click(object sender, RoutedEventArgs e)
    {
        var staff = StaffCombo.SelectedItem as Staff;
        if (staff == null) { MessageBox.Show("Select a staff member."); return; }

        var location = LocationCombo.SelectedItem as Location;
        if (location == null) { MessageBox.Show("Select a location."); return; }

        var taskType = ((ComboBoxItem)TaskTypeCombo.SelectedItem).Content.ToString()!;

        try
        {
            using var ctx = new WarehouseContext();
            ctx.WorkAssignments.Add(new WorkAssignment
            {
                OrderId = _orderId,
                StaffId = staff.StaffId,
                LocationId = location.LocationId,
                TaskType = taskType,
                DueDate = DueDatePicker.SelectedDate,
                Status = "Pending"
            });
            ctx.SaveChanges();

            MessageBox.Show("Work assignment created.", "Done",
                            MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed: {ex.InnerException?.Message ?? ex.Message}",
                            "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
