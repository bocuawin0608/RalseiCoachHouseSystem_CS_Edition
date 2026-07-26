using System.IO;
using System.Windows;
using System.Xml.Serialization;
using RalseiWarehouse.Data;
using RalseiWarehouse.Models;

namespace RalseiWarehouse.Windows;

public class StockReportItem
{
    public string SKU { get; set; } = "";
    public string ProductName { get; set; } = "";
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
        LoadData();
    }

    private void LoadData()
    {
        using var ctx = new WarehouseContext();

        var stockMap = ctx.StockTransactions
            .GroupBy(st => st.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(st => st.Quantity));

        _allItems = ctx.Products.ToList().Select(p =>
        {
            var stock = stockMap.GetValueOrDefault(p.ProductId, 0);
            return new StockReportItem
            {
                SKU = p.SKU,
                ProductName = p.Name,
                CurrentStock = stock,
                ReorderLevel = p.ReorderLevel,
                Status = stock < p.ReorderLevel ? "Low" : "OK"
            };
        }).OrderBy(r => r.Status).ThenBy(r => r.SKU).ToList();

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        StockGrid.ItemsSource = LowStockFilter.IsChecked == true
            ? _allItems.Where(r => r.Status == "Low").ToList()
            : _allItems;
    }

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        ApplyFilter();
    }

    private void RefreshBtn_Click(object sender, RoutedEventArgs e)
    {
        LoadData();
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
            "SKU,Product,CurrentStock,ReorderLevel,Status"
        };

        foreach (var item in _allItems)
        {
            lines.Add($"{EscapeCsv(item.SKU)},{EscapeCsv(item.ProductName)},{item.CurrentStock},{item.ReorderLevel},{item.Status}");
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
