using System.Windows;
using RalseiWarehouse.Data;

namespace RalseiWarehouse.Windows;

public class AssignmentDisplay
{
    public int AssignmentId { get; set; }
    public int? OrderId { get; set; }
    public string StaffName { get; set; } = "";
    public string TaskType { get; set; } = "";
    public string LocationCode { get; set; } = "";
    public DateTime? DueDate { get; set; }
    public string Status { get; set; } = "";
    public bool IsOverdue => DueDate.HasValue && DueDate.Value < DateTime.Now
                             && Status != "Done" && Status != "Cancelled";
}

public partial class WorkAssignmentListWindow : Window
{
    public WorkAssignmentListWindow()
    {
        InitializeComponent();
        LoadAssignments();
    }

    private void LoadAssignments()
    {
        using var ctx = new WarehouseContext();
        var waList = ctx.WorkAssignments.OrderByDescending(wa => wa.AssignedDate).ToList();
        var staffMap = ctx.Staff.ToDictionary(s => s.StaffId, s => s.FullName);
        var locMap = ctx.Locations.ToDictionary(l => l.LocationId, l => l.Code);

        AssignmentsGrid.ItemsSource = waList.Select(wa => new AssignmentDisplay
        {
            AssignmentId = wa.AssignmentId,
            OrderId = wa.OrderId,
            StaffName = wa.StaffId != 0 ? staffMap.GetValueOrDefault(wa.StaffId, "") : "",
            TaskType = wa.TaskType,
            LocationCode = wa.LocationId.HasValue
                ? locMap.GetValueOrDefault(wa.LocationId.Value, "") : "",
            DueDate = wa.DueDate,
            Status = wa.Status
        }).ToList();
    }
}
