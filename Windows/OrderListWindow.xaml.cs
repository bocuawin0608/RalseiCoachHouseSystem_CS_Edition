using System.Windows;
using System.Windows.Controls;
using RalseiWarehouse.Data;

namespace RalseiWarehouse.Windows;

public class OrderDisplay
{
    public int OrderId { get; set; }
    public string Type { get; set; } = "";
    public string PartnerName { get; set; } = "";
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
        ApproveBtn.IsEnabled = selected != null && selected.Status == "Pending";
        TaskBtn.IsEnabled = selected != null && selected.Status == "Approved";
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

        // For Sales orders, check stock sufficiency
        if (order.Type == "Sales")
        {
            var stockMap = ctx.StockTransactions
                .GroupBy(st => st.ProductId)
                .ToDictionary(g => g.Key, g => g.Sum(st => st.Quantity));

            var lines = ctx.OrderDetails.Where(od => od.OrderId == order.OrderId).ToList();
            var shortages = new List<string>();

            foreach (var line in lines)
            {
                var product = ctx.Products.Find(line.ProductId);
                var available = stockMap.GetValueOrDefault(line.ProductId, 0);
                if (available < line.Quantity)
                {
                    shortages.Add($"  {product?.SKU ?? "#" + line.ProductId}: need {line.Quantity}, have {available}");
                }
            }

            if (shortages.Count > 0)
            {
                MessageBox.Show(
                    "Cannot approve — insufficient stock:\n" + string.Join("\n", shortages),
                    "Stock Check Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }

        order.Status = "Approved";
        ctx.SaveChanges();
        LoadOrders();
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
}
