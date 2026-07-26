using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using RalseiWarehouse.Data;
using RalseiWarehouse.Models;

namespace RalseiWarehouse.Windows;

public class OrderLineItem
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public partial class OrderWindow : Window
{
    private readonly ObservableCollection<OrderLineItem> _lines = new();

    public OrderWindow()
    {
        InitializeComponent();
        LineItemsGrid.ItemsSource = _lines;
        TypeCombo.SelectionChanged += TypeCombo_SelectionChanged;
        TypeCombo.SelectedIndex = 0;
        LoadProducts();
    }

    private void LoadPartners()
    {
        using var ctx = new WarehouseContext();
        var type = ((ComboBoxItem)TypeCombo.SelectedItem).Content.ToString();
        var filtered = ctx.Partners
            .Where(p => p.Type == (type == "Purchase" ? "Supplier" : "Customer"))
            .OrderBy(p => p.Name)
            .ToList();
        PartnerCombo.ItemsSource = filtered;
        PartnerCombo.SelectedIndex = filtered.Count > 0 ? 0 : -1;
    }

    private void LoadProducts()
    {
        using var ctx = new WarehouseContext();
        ProductCombo.ItemsSource = ctx.Products.OrderBy(p => p.SKU).ToList();
        ProductCombo.SelectedIndex = 0;
    }

    private void TypeCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        LoadPartners();
    }

    private void AddLineBtn_Click(object sender, RoutedEventArgs e)
    {
        var product = ProductCombo.SelectedItem as Product;
        if (product == null) { MessageBox.Show("Select a product."); return; }
        if (!int.TryParse(QtyBox.Text.Trim(), out var qty) || qty <= 0)
        { MessageBox.Show("Enter a valid quantity."); return; }
        if (!decimal.TryParse(PriceBox.Text.Trim(), out var price) || price < 0)
        { MessageBox.Show("Enter a valid unit price."); return; }

        _lines.Add(new OrderLineItem
        {
            ProductId = product.ProductId,
            ProductName = $"{product.SKU} â€” {product.Name}",
            Quantity = qty,
            UnitPrice = price
        });

        QtyBox.Clear();
        PriceBox.Clear();
        ProductCombo.SelectedIndex = 0;
    }

    private void RemoveBtn_Click(object sender, RoutedEventArgs e)
    {
        if (LineItemsGrid.SelectedItem is OrderLineItem item)
            _lines.Remove(item);
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        var partner = PartnerCombo.SelectedItem as Partner;
        if (partner == null) { MessageBox.Show("Select a partner."); return; }
        if (_lines.Count == 0) { MessageBox.Show("Add at least one line item."); return; }

        try
        {
            using var ctx = new WarehouseContext();
            var order = new Order
            {
                Type = ((ComboBoxItem)TypeCombo.SelectedItem).Content.ToString()!,
                PartnerId = partner.PartnerId,
                CreatedByStaffId = Session.CurrentUser!.StaffId,
                Status = "Pending"
            };

            foreach (var line in _lines)
            {
                order.OrderDetails.Add(new OrderDetail
                {
                    ProductId = line.ProductId,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice
                });
            }

            ctx.Orders.Add(order);
            ctx.SaveChanges();

            MessageBox.Show($"Order #{order.OrderId} created successfully.", "Saved",
                            MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Save failed: {ex.InnerException?.Message ?? ex.Message}",
                            "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
