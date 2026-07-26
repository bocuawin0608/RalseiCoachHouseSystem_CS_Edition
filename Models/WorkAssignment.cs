namespace RalseiWarehouse.Models;

public class WorkAssignment
{
    public int AssignmentId { get; set; }
    public int? OrderId { get; set; }
    public int StaffId { get; set; }
    public int? LocationId { get; set; }
    public string TaskType { get; set; } = string.Empty;
    public DateTime AssignedDate { get; set; } = DateTime.Now;
    public DateTime? DueDate { get; set; }
    public DateTime? StartedDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public string Status { get; set; } = "Pending";
}
