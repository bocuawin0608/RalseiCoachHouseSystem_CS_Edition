using System.Collections;
using System.Windows;
using System.Windows.Controls;
using RalseiWarehouse.Data;

namespace RalseiWarehouse.Windows;

public class InvReportItem
{
    public int ProductId { get; set; }
    public string SKU { get; set; } = "";
    public string ProductName { get; set; } = "";
    public int CurrentStock { get; set; }
    public int ReorderLevel { get; set; }
    public string DaysSinceLastMove { get; set; } = "";
    public string Status { get; set; } = "";
    public string AlertLevel { get; set; } = "";
}

public class PipeReportItem
{
    public int OrderId { get; set; }
    public string Type { get; set; } = "";
    public string PartnerName { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime OrderDate { get; set; }
    public int DaysWaiting { get; set; }
}

public class StaffPerfItem
{
    public string StaffName { get; set; } = "";
    public int TasksCompleted { get; set; }
    public double AvgDaysToComplete { get; set; }
}

public class OverdueItem
{
    public int? OrderId { get; set; }
    public string StaffName { get; set; } = "";
    public string TaskType { get; set; } = "";
    public DateTime AssignedDate { get; set; }
    public DateTime? DueDate { get; set; }
    public int DaysOverdue { get; set; }
}

public class MoveSummaryItem
{
    public string ProductName { get; set; } = "";
    public string SKU { get; set; } = "";
    public int TotalIn { get; set; }
    public int TotalOut { get; set; }
    public int Net { get; set; }
    public int Transfers { get; set; }
    public int Adjustments { get; set; }
    public int Turnover { get; set; }
}

public class PartnerActivityItem
{
    public string PartnerName { get; set; } = "";
    public string Type { get; set; } = "";
    public int OrderCount { get; set; }
    public decimal TotalValue { get; set; }
}

public partial class ReportsWindow : Window
{
    private List<InvReportItem> _invData = new();

    public ReportsWindow()
    {
        InitializeComponent();
        LoadInventory();
        LoadPipeline();
        LoadStaffPerf();
        LoadMovements();
        LoadPartners();
    }

    // ─── Tab 1: Inventory Status ────────────────────────────────────

    private void LoadInventory()
    {
        using var ctx = new WarehouseContext();

        var lastMove = ctx.StockTransactions
            .GroupBy(st => st.ProductId)
            .ToDictionary(g => g.Key, g => g.Max(st => (DateTime?)st.TransactionDate));

        _invData = ctx.Products.ToList().Select(p =>
        {
            var stock = ctx.StockTransactions
                .Where(t => t.ProductId == p.ProductId)
                .Sum(t => (int?)t.Quantity) ?? 0;

            var last = lastMove.GetValueOrDefault(p.ProductId);
            var daysSince = last.HasValue ? (DateTime.Now - last.Value).Days : -1;
            var daysStr = daysSince < 0 ? "No movement" : $"{daysSince} days";

            string status, alert;
            if (!p.IsActive)
            {
                status = stock > 0 ? "Discontinued — Clear Remaining" : "Retired";
                alert = "Inactive";
            }
            else if (daysSince >= 60 && stock > 0)
            {
                status = $"Dead stock — {daysSince} days";
                alert = "Dead";
            }
            else if (stock == 0)
            {
                status = "Out of Stock — Reorder";
                alert = "Reorder";
            }
            else if (stock < p.ReorderLevel)
            {
                status = $"Low ({stock} / {p.ReorderLevel})";
                alert = "Reorder";
            }
            else
            {
                status = "Healthy";
                alert = "OK";
            }

            return new InvReportItem
            {
                ProductId = p.ProductId,
                SKU = p.SKU,
                ProductName = p.Name,
                CurrentStock = stock,
                ReorderLevel = p.ReorderLevel,
                DaysSinceLastMove = daysStr,
                Status = status,
                AlertLevel = alert
            };
        }).OrderBy(r => r.AlertLevel).ThenBy(r => r.SKU).ToList();

        ApplyInvFilter();
    }

    private void ApplyInvFilter()
    {
        var filtered = _invData.AsEnumerable();
        if (InvLowFilter.IsChecked == true)
            filtered = filtered.Where(r => r.AlertLevel == "Reorder");
        if (InvDeadFilter.IsChecked == true)
            filtered = filtered.Where(r => r.AlertLevel == "Dead");
        InvGrid.ItemsSource = filtered.ToList();
    }

    private void InvFilter_Changed(object sender, RoutedEventArgs e) => ApplyInvFilter();
    private void InvRefresh_Click(object sender, RoutedEventArgs e) => LoadInventory();

    private void InvGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        var item = InvGrid.SelectedItem as InvReportItem;
        if (item != null)
            new ProductLedgerWindow(item.ProductId, item.ProductName).ShowDialog();
    }

    // ─── Tab 2: Order Pipeline ──────────────────────────────────────

    private void LoadPipeline()
    {
        using var ctx = new WarehouseContext();
        var list = ctx.Orders
            .Where(o => o.Status != "Completed" && o.Status != "Cancelled")
            .Select(o => new
            {
                o.OrderId,
                o.Type,
                o.Status,
                o.OrderDate,
                PartnerName = o.Partner.Name
            })
            .ToList()
            .Select(o => new PipeReportItem
            {
                OrderId = o.OrderId,
                Type = o.Type,
                PartnerName = o.PartnerName,
                Status = o.Status,
                OrderDate = o.OrderDate,
                DaysWaiting = (DateTime.Now - o.OrderDate).Days
            })
            .OrderByDescending(o => o.DaysWaiting)
            .ToList();

        PipeGrid.ItemsSource = list;
    }

    private void PipeRefresh_Click(object sender, RoutedEventArgs e) => LoadPipeline();

    private void PipeGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        var item = PipeGrid.SelectedItem as PipeReportItem;
        if (item != null)
            new OrderDetailWindow(item.OrderId).ShowDialog();
    }

    // ─── Tab 3: Staff Performance ───────────────────────────────────

    private void LoadStaffPerf()
    {
        using var ctx = new WarehouseContext();
        var staffMap = ctx.Staff.ToDictionary(s => s.StaffId, s => s.FullName);
        var locMap = ctx.Locations.ToDictionary(l => l.LocationId, l => l.Code);

        var done = ctx.WorkAssignments.Where(w => w.Status == "Done").ToList();
        var byStaff = done.GroupBy(w => w.StaffId);

        StaffPerfGrid.ItemsSource = byStaff.Select(g =>
        {
            var avgDays = g.Average(w => (w.CompletedDate!.Value - w.AssignedDate).TotalDays);
            return new StaffPerfItem
            {
                StaffName = staffMap.GetValueOrDefault(g.Key, "Unknown"),
                TasksCompleted = g.Count(),
                AvgDaysToComplete = avgDays
            };
        }).OrderByDescending(s => s.TasksCompleted).ToList();

        var overdue = ctx.WorkAssignments
            .Where(w => w.Status != "Done" && w.DueDate < DateTime.Now)
            .ToList();

        OverdueGrid.ItemsSource = overdue.Select(w =>
        {
            var staffName = staffMap.GetValueOrDefault(w.StaffId, "");
            var overdueDays = w.DueDate.HasValue
                ? (DateTime.Now - w.DueDate.Value).Days : 0;
            return new OverdueItem
            {
                OrderId = w.OrderId,
                StaffName = staffName,
                TaskType = w.TaskType,
                AssignedDate = w.AssignedDate,
                DueDate = w.DueDate,
                DaysOverdue = overdueDays
            };
        }).OrderByDescending(o => o.DaysOverdue).ToList();
    }

    private void StaffRefresh_Click(object sender, RoutedEventArgs e) => LoadStaffPerf();

    // ─── Tab 4: Movement Summary ────────────────────────────────────

    private void LoadMovements()
    {
        using var ctx = new WarehouseContext();
        var prodMap = ctx.Products.ToDictionary(p => p.ProductId);

        var data = ctx.StockTransactions
            .GroupBy(st => st.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                TotalIn = g.Where(t => t.Type == "In").Sum(t => (int?)t.Quantity) ?? 0,
                TotalOut = g.Where(t => t.Type == "Out").Sum(t => (int?)Math.Abs(t.Quantity)) ?? 0,
                Transfers = g.Where(t => t.Type == "Transfer").Sum(t => (int?)Math.Abs(t.Quantity)) ?? 0,
                Adjustments = g.Where(t => t.Type == "Adjustment").Sum(t => (int?)Math.Abs(t.Quantity)) ?? 0
            })
            .ToList();

        MoveGrid.ItemsSource = data.Select(d =>
        {
            var p = prodMap.GetValueOrDefault(d.ProductId);
            var name = p?.Name ?? $"#{d.ProductId}";
            var sku = p?.SKU ?? "";
            return new MoveSummaryItem
            {
                ProductName = name,
                SKU = sku,
                TotalIn = d.TotalIn,
                TotalOut = d.TotalOut,
                Net = d.TotalIn - d.TotalOut,
                Transfers = d.Transfers,
                Adjustments = d.Adjustments,
                Turnover = d.TotalIn + d.TotalOut
            };
        }).OrderByDescending(m => m.Turnover).ToList();
    }

    private void MoveRefresh_Click(object sender, RoutedEventArgs e) => LoadMovements();

    // ─── Tab 5: Partner Activity ────────────────────────────────────

    private void LoadPartners()
    {
        using var ctx = new WarehouseContext();

        var data = ctx.Orders
            .Join(ctx.OrderDetails, o => o.OrderId, od => od.OrderId, (o, od) => new { o, od })
            .GroupBy(x => new { x.o.PartnerId, x.o.Partner.Name, x.o.Partner.Type })
            .Select(g => new
            {
                g.Key.Name,
                g.Key.Type,
                OrderCount = g.Select(x => x.o.OrderId).Distinct().Count(),
                TotalValue = g.Sum(x => (decimal?)x.od.Quantity * x.od.UnitPrice) ?? 0
            })
            .ToList();

        PartnerGrid.ItemsSource = data.Select(d => new PartnerActivityItem
        {
            PartnerName = d.Name,
            Type = d.Type,
            OrderCount = d.OrderCount,
            TotalValue = d.TotalValue
        }).OrderByDescending(p => p.TotalValue).ToList();
    }

    private void PartnerRefresh_Click(object sender, RoutedEventArgs e) => LoadPartners();

    // ─── Export All to Excel ─────────────────────────────────────────

    private void ExportAll_Click(object sender, RoutedEventArgs e)
    {
        var sfd = new Microsoft.Win32.SaveFileDialog
        {
            FileName = "WarehouseReports.xlsx",
            Filter = "Excel files (*.xlsx)|*.xlsx|All files (*.*)|*.*"
        };
        if (sfd.ShowDialog() != true) return;

        using var workbook = new ClosedXML.Excel.XLWorkbook();
        WriteSheet(workbook, "Inventory", InvGrid);
        WriteSheet(workbook, "Order Pipeline", PipeGrid);
        WriteSheet(workbook, "Staff Performance", StaffPerfGrid);
        WriteSheet(workbook, "Overdue Tasks", OverdueGrid);
        WriteSheet(workbook, "Movement Summary", MoveGrid);
        WriteSheet(workbook, "Partner Activity", PartnerGrid);

        workbook.SaveAs(sfd.FileName);
        MessageBox.Show($"Exported to {sfd.FileName}", "Done", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private static void WriteSheet(ClosedXML.Excel.XLWorkbook wb, string name, DataGrid grid)
    {
        var ws = wb.Worksheets.Add(name);
        var columns = grid.Columns;

        for (int ci = 0; ci < columns.Count; ci++)
            ws.Cell(1, ci + 1).Value = columns[ci].Header?.ToString() ?? "";

        var items = grid.ItemsSource as IEnumerable;
        if (items == null) return;

        int row = 2;
        foreach (var item in items)
        {
            for (int ci = 0; ci < columns.Count; ci++)
            {
                if (columns[ci] is not DataGridTextColumn tc) continue;
                var path = (tc.Binding as System.Windows.Data.Binding)?.Path.Path;
                if (path == null) continue;
                var prop = item.GetType().GetProperty(path);
                if (prop == null) continue;
                var val = prop.GetValue(item);

                if (val is int i) ws.Cell(row, ci + 1).Value = i;
                else if (val is decimal d) ws.Cell(row, ci + 1).Value = d;
                else if (val is double db) ws.Cell(row, ci + 1).Value = db;
                else if (val is DateTime dt) ws.Cell(row, ci + 1).Value = dt;
                else ws.Cell(row, ci + 1).Value = val?.ToString() ?? "";
            }
            row++;
        }

        ws.Columns().AdjustToContents();
    }
}
