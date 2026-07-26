namespace RalseiWarehouse.Models;

public class StockTransaction
{
    public int TransactionId { get; set; }
    public int ProductId { get; set; }
    public int LocationId { get; set; }
    public int? OrderId { get; set; }
    public int StaffId { get; set; }
    public string Type { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public DateTime TransactionDate { get; set; } = DateTime.Now;
    public Location Location { get; set; } = null!;
    public Staff Staff { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
