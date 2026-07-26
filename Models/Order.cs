namespace RalseiWarehouse.Models;

public class Order
{
    public int OrderId { get; set; }
    public string Type { get; set; } = string.Empty;
    public int PartnerId { get; set; }
    public int CreatedByStaffId { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.Now;
    public string Status { get; set; } = "Pending";
    public int? ApprovedByStaffId { get; set; }
    public DateTime? ApprovedDate { get; set; }
    public List<OrderDetail> OrderDetails { get; set; } = new();
    public Partner Partner { get; set; } = null!;
}
