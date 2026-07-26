using System.Windows;
using System.Windows.Controls;
using RalseiWarehouse.Data;
using RalseiWarehouse.Models;

namespace RalseiWarehouse.Windows;

public partial class CreateTaskWindow : Window
{
    private readonly int _orderId;

    public CreateTaskWindow(int orderId, string orderType)
    {
        InitializeComponent();
        _orderId = orderId;
        OrderIdLabel.Text = $"#{orderId} ({orderType})";

        LoadStaff();
        LoadLocations();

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

    private void LoadLocations()
    {
        using var ctx = new WarehouseContext();
        LocationCombo.ItemsSource = ctx.Locations.OrderBy(l => l.Code).ToList();
        if (LocationCombo.Items.Count > 0) LocationCombo.SelectedIndex = 0;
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
