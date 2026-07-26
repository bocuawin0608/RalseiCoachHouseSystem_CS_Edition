using System.Windows;
using RalseiWarehouse.Data;

namespace RalseiWarehouse.Windows;

public class TaskDisplay
{
    public int AssignmentId { get; set; }
    public int? OrderId { get; set; }
    public string TaskType { get; set; } = "";
    public string LocationCode { get; set; } = "";
    public DateTime AssignedDate { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? StartedDate { get; set; }
    public string Status { get; set; } = "";
}

public partial class MyTasksWindow : Window
{
    public MyTasksWindow()
    {
        InitializeComponent();
        LoadTasks();
    }

    private void LoadTasks()
    {
        using var ctx = new WarehouseContext();
        var assignments = ctx.WorkAssignments
            .Where(wa => wa.StaffId == Session.CurrentUser!.StaffId && wa.Status != "Done")
            .ToList();

        var locMap = ctx.Locations.ToDictionary(l => l.LocationId, l => l.Code);

        var list = assignments
            .Select(wa => new TaskDisplay
            {
                AssignmentId = wa.AssignmentId,
                OrderId = wa.OrderId,
                TaskType = wa.TaskType,
                LocationCode = wa.LocationId.HasValue
                    ? locMap.GetValueOrDefault(wa.LocationId.Value, "") : "",
                AssignedDate = wa.AssignedDate,
                DueDate = wa.DueDate,
                StartedDate = wa.StartedDate,
                Status = wa.Status
            })
            .OrderBy(x => x.DueDate ?? x.AssignedDate)
            .ToList();

        TasksGrid.ItemsSource = list;
    }

    private void TasksGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        var t = TasksGrid.SelectedItem as TaskDisplay;
        if (t == null)
        {
            StartBtn.IsEnabled = false;
            CompleteBtn.IsEnabled = false;
            return;
        }
        StartBtn.IsEnabled = t.Status == "Pending";
        CompleteBtn.IsEnabled = t.Status == "InProgress";
    }

    private void StartBtn_Click(object sender, RoutedEventArgs e)
    {
        var t = TasksGrid.SelectedItem as TaskDisplay;
        if (t == null || t.Status != "Pending") return;

        using var ctx = new WarehouseContext();
        var wa = ctx.WorkAssignments.Find(t.AssignmentId);
        if (wa == null) return;

        wa.Status = "InProgress";
        wa.StartedDate = DateTime.Now;
        ctx.SaveChanges();

        LoadTasks();
    }

    private void CompleteBtn_Click(object sender, RoutedEventArgs e)
    {
        var t = TasksGrid.SelectedItem as TaskDisplay;
        if (t == null || t.Status != "InProgress") return;

        try
        {
            using var ctx = new WarehouseContext();
            var wa = ctx.WorkAssignments.Find(t.AssignmentId);
            if (wa == null) return;

            var order = ctx.Orders.Find(wa.OrderId);

            // Block if parent order is Cancelled
            if (order != null && order.Status == "Cancelled")
            {
                MessageBox.Show("Cannot complete â€” the parent order has been cancelled.",
                                "Blocked", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var movesStock = wa.TaskType is "Receiving" or "Picking";

            // For Picking (Sales orders), re-run stock check
            if (wa.TaskType == "Picking" && order != null)
            {
                var stockMap = ctx.StockTransactions
                    .GroupBy(st => st.ProductId)
                    .ToDictionary(g => g.Key, g => g.Sum(st => st.Quantity));

                var committed = ctx.Orders
                    .Where(o => o.Type == "Sales" && o.Status == "Approved"
                             && o.OrderId != order.OrderId)
                    .Join(ctx.OrderDetails, o => o.OrderId, od => od.OrderId, (o, od) => od)
                    .GroupBy(od => od.ProductId)
                    .ToDictionary(g => g.Key, g => g.Sum(od => od.Quantity));

                var lines = ctx.OrderDetails.Where(od => od.OrderId == order.OrderId).ToList();
                var shortages = new List<string>();

                foreach (var line in lines)
                {
                    var product = ctx.Products.Find(line.ProductId);
                    var physical = stockMap.GetValueOrDefault(line.ProductId, 0);
                    var committedQty = committed.GetValueOrDefault(line.ProductId, 0);
                    var available = physical - committedQty;

                    if (available < line.Quantity)
                    {
                        shortages.Add(
                            $"  {product?.SKU ?? "#" + line.ProductId}: need {line.Quantity}, have {available}");
                    }
                }

                if (shortages.Count > 0)
                {
                    MessageBox.Show(
                        "Insufficient stock to complete this task:\n" + string.Join("\n", shortages),
                        "Stock Check Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            if (movesStock && wa.LocationId == null)
            {
                MessageBox.Show("Task has no location assigned â€” cannot write stock movement.",
                                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (movesStock && order != null)
            {
                var lines = ctx.OrderDetails.Where(od => od.OrderId == order.OrderId).ToList();
                var isIn = order.Type == "Purchase";

                foreach (var line in lines)
                {
                    ctx.StockTransactions.Add(new Models.StockTransaction
                    {
                        ProductId = line.ProductId,
                        LocationId = wa.LocationId!.Value,
                        OrderId = order.OrderId,
                        StaffId = Session.CurrentUser!.StaffId,
                        Type = isIn ? "In" : "Out",
                        Quantity = isIn ? line.Quantity : -line.Quantity
                    });
                }
            }

            wa.Status = "Done";
            wa.CompletedDate = DateTime.Now;

            if (order != null)
            {
                var anyPending = ctx.WorkAssignments.Any(
                    wa2 => wa2.OrderId == order.OrderId && wa2.Status != "Done");

                if (!anyPending)
                    order.Status = "Completed";
            }

            ctx.SaveChanges();
            LoadTasks();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to complete task: {ex.InnerException?.Message ?? ex.Message}",
                            "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
