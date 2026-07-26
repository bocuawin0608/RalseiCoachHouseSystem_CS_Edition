using System.IO;
using System.Windows;
using System.Xml.Serialization;
using RalseiWarehouse.Data;
using RalseiWarehouse.Models;

namespace RalseiWarehouse.Windows;

public class StockReportItem
{
    public int ProductId { get; set; }
    public string SKU { get; set; } = "";
    public string ProductName { get; set; } = "";
    public bool IsActive { get; set; }
    public int CurrentStock { get; set; }
    public int ReorderLevel { get; set; }
    public string Status { get; set; } = "";
}

public partial class StockReportWindow : Window
{
    private List<StockReportItem> _allItems = new();

    public StockReportWindow()
    {
        InitializeComponent();
        Loaded += (s, e) => LoadData();
    }

    private void LoadData()
    {
        using var ctx = new WarehouseContext();

        _allItems = ctx.Products.ToList().Select(p =>
        {
            var stock = ctx.StockTransactions
                .Where(t => t.ProductId == p.ProductId)
                .Sum(t => (int?)t.Quantity) ?? 0;

            var status = (p.IsActive, stock) switch
            {
                (true, > 0) => "In Stock",
                (true, 0)   => "Out of Stock - Reorder",
                (false, > 0) => "Discontinued - Clear Remaining",
                (false, 0)  => "Retired",
                _ => "Unknown"
            };

            return new StockReportItem
            {
                ProductId = p.ProductId,
                SKU = p.SKU,
                ProductName = p.Name,
                IsActive = p.IsActive,
                CurrentStock = stock,
                ReorderLevel = p.ReorderLevel,
                Status = status
            };
        }).OrderBy(r => r.IsActive).ThenBy(r => r.CurrentStock).ThenBy(r => r.SKU).ToList();

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var filtered = _allItems.AsEnumerable();

        if (LowStockFilter.IsChecked == true)
            filtered = filtered.Where(r => r.Status == "Out of Stock - Reorder");

        if (ShowInactiveFilter.IsChecked == false)
            filtered = filtered.Where(r => r.IsActive);

        if (StockGrid != null)
            StockGrid.ItemsSource = filtered.ToList();
    }

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        ApplyFilter();
    }

    private void StockGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        HistoryBtn.IsEnabled = StockGrid.SelectedItem != null;
    }

    private void RefreshBtn_Click(object sender, RoutedEventArgs e)
    {
        LoadData();
    }

    private void StockGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        var item = StockGrid.SelectedItem as StockReportItem;
        if (item != null)
            new ProductLedgerWindow(item.ProductId, item.ProductName).ShowDialog();
    }

    private void HistoryBtn_Click(object sender, RoutedEventArgs e)
    {
        var item = StockGrid.SelectedItem as StockReportItem;
        if (item != null)
            new ProductLedgerWindow(item.ProductId, item.ProductName).ShowDialog();
    }

    private void ExportCsvBtn_Click(object sender, RoutedEventArgs e)
    {
        var save = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "CSV Files (*.csv)|*.csv",
            FileName = $"StockReport_{DateTime.Now:yyyyMMdd}.csv"
        };

        if (save.ShowDialog() != true) return;

        var lines = new List<string>
        {
            "SKU,Product,Active,CurrentStock,ReorderLevel,Status"
        };

        foreach (var item in _allItems)
        {
            lines.Add($"{EscapeCsv(item.SKU)},{EscapeCsv(item.ProductName)},{item.IsActive},{item.CurrentStock},{item.ReorderLevel},{EscapeCsv(item.Status)}");
        }

        File.WriteAllText(save.FileName, string.Join(Environment.NewLine, lines));
        MessageBox.Show($"Exported to {save.FileName}", "Done", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ExportXmlBtn_Click(object sender, RoutedEventArgs e)
    {
        var save = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "XML Files (*.xml)|*.xml",
            FileName = $"StockReport_{DateTime.Now:yyyyMMdd}.xml"
        };

        if (save.ShowDialog() != true) return;

        var serializer = new XmlSerializer(typeof(List<StockReportItem>));
        using var writer = new StreamWriter(save.FileName);
        serializer.Serialize(writer, _allItems);

        MessageBox.Show($"Exported to {save.FileName}", "Done", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
