namespace RalseiWarehouse.Models;

public class Location
{
    public int LocationId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? Zone { get; set; }
    public string? Description { get; set; }
}
