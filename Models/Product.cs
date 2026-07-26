namespace RalseiWarehouse.Models;

public class Product
{
    public int ProductId { get; set; }
    public string SKU { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string? Category { get; set; }
    public int ReorderLevel { get; set; }
    public bool IsActive { get; set; } = true;
}
