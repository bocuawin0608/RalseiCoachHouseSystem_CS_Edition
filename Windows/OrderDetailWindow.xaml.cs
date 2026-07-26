using System.Windows;
using Microsoft.EntityFrameworkCore;
using RalseiWarehouse.Data;

namespace RalseiWarehouse.Windows;

public class OrderLineDisplay
{
    public string ProductName { get; set; } = "";
    public string SKU { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Total => Quantity * UnitPrice;
}

public class OrderAssignDisplay
{
    public string StaffName { get; set; } = "";
    public string TaskType { get; set; } = "";
    public string LocationCode { get; set; } = "";
    public DateTime? DueDate { get; set; }
    public string Status { get; set; } = "";
}

public class OrderTxDisplay
{
    public string DateStr { get; set; } = "";
    public string Type { get; set; } = "";
    public int Quantity { get; set; }
    public string LocationCode { get; set; } = "";
    public string StaffName { get; set; } = "";
}

public partial class OrderDetailWindow : Window
{
    public OrderDetailWindow(int orderId)
    {
        InitializeComponent();

        using var ctx = new WarehouseContext();

        var order = ctx.Orders
            .Include(o => o.OrderDetails).ThenInclude(od => od.Product)
            .Include(o => o.Partner)
            .FirstOrDefault(o => o.OrderId == orderId);

        if (order == null)
        {
            HeaderText.Text = "Order not found.";
            return;
        }

        HeaderText.Text = $"Order #{order.OrderId} â€” {order.Type}";
        InfoText.Text = $"Partner: {order.Partner.Name}  |  Status: {order.Status}  |  Date: {order.OrderDate:yyyy-MM-dd}";

        // Line items
        LinesGrid.ItemsSource = order.OrderDetails.Select(od => new OrderLineDisplay
        {
            ProductName = od.Product.Name,
            SKU = od.Product.SKU,
            Quantity = od.Quantity,
            UnitPrice = od.UnitPrice
        }).ToList();

        // Work assignments
        var staffMap = ctx.Staff.ToDictionary(s => s.StaffId, s => s.FullName);
        var locMap = ctx.Locations.ToDictionary(l => l.LocationId, l => l.Code);

        var assignments = ctx.WorkAssignments
            .Where(wa => wa.OrderId == orderId)
            .OrderBy(wa => wa.AssignedDate)
            .ToList();

        AssignGrid.ItemsSource = assignments.Select(wa => new OrderAssignDisplay
        {
            StaffName = staffMap.GetValueOrDefault(wa.StaffId, ""),
            TaskType = wa.TaskType,
            LocationCode = wa.LocationId.HasValue
                ? locMap.GetValueOrDefault(wa.LocationId.Value, "") : "",
            DueDate = wa.DueDate,
            Status = wa.Status
        }).ToList();

        // Stock transactions
        var txs = ctx.StockTransactions
            .Where(t => t.OrderId == orderId)
            .OrderBy(t => t.TransactionDate)
            .Select(t => new
            {
                t.TransactionDate,
                t.Type,
                t.Quantity,
                LocationCode = t.Location.Code,
                StaffName = t.Staff.FullName
            })
            .ToList();

        StockGrid.ItemsSource = txs.Select(t => new OrderTxDisplay
        {
            DateStr = t.TransactionDate.ToString("yyyy-MM-dd HH:mm"),
            Type = t.Type,
            Quantity = t.Quantity,
            LocationCode = t.LocationCode,
            StaffName = t.StaffName
        }).ToList();
    }
}
