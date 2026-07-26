namespace RalseiWarehouse.Models;

public class Staff
{
    public int StaffId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedDate { get; set; } = DateTime.Now;
}
