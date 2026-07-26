using System.Windows;
using System.Windows.Controls;
using RalseiWarehouse.Data;

namespace RalseiWarehouse.Windows;

public class OrderDisplay
{
    public int OrderId { get; set; }
    public string Type { get; set; } = "";
    public string PartnerName { get; set; } = "";
    public int CreatorId { get; set; }
    public string CreatorName { get; set; } = "";
    public DateTime OrderDate { get; set; }
    public string Status { get; set; } = "";
}

public partial class OrderListWindow : Window
{
    public OrderListWindow()
    {
        InitializeComponent();
        LoadOrders();
    }

    private void LoadOrders()
    {
        using var ctx = new WarehouseContext();
        var list = ctx.Orders
            .Join(ctx.Partners, o => o.PartnerId, p => p.PartnerId, (o, p) => new { o, PartnerName = p.Name })
            .Join(ctx.Staff, x => x.o.CreatedByStaffId, s => s.StaffId, (x, s) => new OrderDisplay
            {
                OrderId = x.o.OrderId,
                Type = x.o.Type,
                PartnerName = x.PartnerName,
                CreatorId = s.StaffId,
                CreatorName = s.FullName,
                OrderDate = x.o.OrderDate,
                Status = x.o.Status
            })
            .OrderByDescending(x => x.OrderDate)
            .ToList();

        OrdersGrid.ItemsSource = list;
    }

    private void OrdersGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        var selected = OrdersGrid.SelectedItem as OrderDisplay;
        if (selected == null)
        {
            ApproveBtn.IsEnabled = false;
            CancelBtn.IsEnabled = false;
            TaskBtn.IsEnabled = false;
            return;
        }
        ApproveBtn.IsEnabled = selected.Status == "Pending"
            && selected.CreatorId != Session.CurrentUser!.StaffId;
        CancelBtn.IsEnabled = selected.Status == "Pending" || selected.Status == "Approved";
        TaskBtn.IsEnabled = selected.Status == "Approved";
    }

    private void NewOrderBtn_Click(object sender, RoutedEventArgs e)
    {
        var win = new OrderWindow();
        win.ShowDialog();
        LoadOrders();
    }

    private void ApproveBtn_Click(object sender, RoutedEventArgs e)
    {
        var selected = OrdersGrid.SelectedItem as OrderDisplay;
        if (selected == null) return;

        using var ctx = new WarehouseContext();
        var order = ctx.Orders.Find(selected.OrderId);
        if (order == null || order.Status != "Pending") return;

        // Segregation of duties: creator cannot approve their own order
        if (order.CreatedByStaffId == Session.CurrentUser!.StaffId)
        {
            MessageBox.Show("You cannot approve an order you created yourself.",
                            "Segregation of Duties", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // For Sales orders, check stock sufficiency
        if (order.Type == "Sales")
        {
            // Physical stock on hand
            var stockMap = ctx.StockTransactions
                .GroupBy(st => st.ProductId)
                .ToDictionary(g => g.Key, g => g.Sum(st => st.Quantity));

            // Quantities already committed to other Approved-but-not-Completed Sales orders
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
                        $"  {product?.SKU ?? "#" + line.ProductId}: need {line.Quantity}, " +
                        $"have {available} ({physical} on hand, {committedQty} committed to other orders)");
                }
            }

            if (shortages.Count > 0)
            {
                MessageBox.Show(
                    "Cannot approve â€” insufficient available stock:\n" + string.Join("\n", shortages),
                    "Stock Check Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }

        order.Status = "Approved";
        order.ApprovedByStaffId = Session.CurrentUser!.StaffId;
        order.ApprovedDate = DateTime.Now;
        ctx.SaveChanges();
        LoadOrders();
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        var selected = OrdersGrid.SelectedItem as OrderDisplay;
        if (selected == null) return;

        var result = MessageBox.Show(
            $"Cancel order #{selected.OrderId}? Any open work assignments will also be cancelled.",
            "Confirm Cancel", MessageBoxButton.YesNo, MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes) return;

        try
        {
            using var ctx = new WarehouseContext();
            var order = ctx.Orders.Find(selected.OrderId);
            if (order == null) return;

            order.Status = "Cancelled";

            // Cascade-cancel all open work assignments for this order
            var openTasks = ctx.WorkAssignments
                .Where(wa => wa.OrderId == order.OrderId && wa.Status != "Done");
            foreach (var task in openTasks)
            {
                task.Status = "Cancelled";
            }

            ctx.SaveChanges();
            LoadOrders();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Cancel failed: {ex.InnerException?.Message ?? ex.Message}",
                            "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void TaskBtn_Click(object sender, RoutedEventArgs e)
    {
        var selected = OrdersGrid.SelectedItem as OrderDisplay;
        if (selected == null || selected.Status != "Approved") return;

        var win = new CreateTaskWindow(selected.OrderId, selected.Type);
        win.ShowDialog();
    }

    private void RefreshBtn_Click(object sender, RoutedEventArgs e)
    {
        LoadOrders();
    }

    private void OrdersGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        var selected = OrdersGrid.SelectedItem as OrderDisplay;
        if (selected != null)
            new OrderDetailWindow(selected.OrderId).ShowDialog();
    }
}
