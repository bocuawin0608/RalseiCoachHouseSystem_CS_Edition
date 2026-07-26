using System.Windows;
using RalseiWarehouse.Data;

namespace RalseiWarehouse.Windows;

public class LedgerEntry
{
    public string DateStr { get; set; } = "";
    public string Type { get; set; } = "";
    public int Quantity { get; set; }
    public string LocationCode { get; set; } = "";
    public string StaffName { get; set; } = "";
    public int? OrderRef { get; set; }
    public int RunningBalance { get; set; }
}

public partial class ProductLedgerWindow : Window
{
    public ProductLedgerWindow(int productId, string productName)
    {
        InitializeComponent();
        TitleText.Text = $"Stock Ledger â€” {productName}";

        using var ctx = new WarehouseContext();
        var history = ctx.StockTransactions
            .Where(t => t.ProductId == productId)
            .OrderBy(t => t.TransactionDate)
            .Select(t => new
            {
                t.TransactionDate,
                t.Type,
                t.Quantity,
                LocationCode = t.Location.Code,
                StaffName = t.Staff.FullName,
                t.OrderId
            })
            .ToList();

        var running = 0;
        LedgerGrid.ItemsSource = history.Select(h => new LedgerEntry
        {
            DateStr = h.TransactionDate.ToString("yyyy-MM-dd HH:mm"),
            Type = h.Type,
            Quantity = h.Quantity,
            LocationCode = h.LocationCode,
            StaffName = h.StaffName,
            OrderRef = h.OrderId,
            RunningBalance = (running += h.Quantity)
        }).ToList();
    }
}
