using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;
using RalseiWarehouse.Data;
using RalseiWarehouse.Models;

namespace RalseiWarehouse.Windows;

public partial class MasterDataWindow : Window
{
    private enum EntityType { Location, Product, Partner }
    private EntityType _currentEntity;
    private bool _isAdding;
    private bool _isEditing;
    private object? _selectedItem;

    public MasterDataWindow()
    {
        InitializeComponent();
        EntityCombo.SelectedIndex = 0;
    }

    // â”€â”€â”€ Data loading â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private void LoadData()
    {
        using var ctx = new WarehouseContext();
        switch (_currentEntity)
        {
            case EntityType.Location:
                DataGrid.ItemsSource = ctx.Locations.OrderBy(l => l.Code).ToList();
                break;
            case EntityType.Product:
                DataGrid.ItemsSource = ctx.Products.OrderBy(p => p.SKU).ToList();
                break;
            case EntityType.Partner:
                DataGrid.ItemsSource = ctx.Partners.OrderBy(p => p.Name).ToList();
                break;
        }
        _selectedItem = null;
        EditBtn.IsEnabled = false;
        DeleteBtn.IsEnabled = false;
        ClearForm();
    }

    // â”€â”€â”€ Entity switching â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private void EntityCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (EntityCombo.SelectedItem is not ComboBoxItem item) return;
        _currentEntity = (EntityType)EntityCombo.SelectedIndex;
        EntityTitle.Text = item.Content?.ToString() ?? "";

        LocationFields.Visibility = _currentEntity == EntityType.Location ? Visibility.Visible : Visibility.Collapsed;
        ProductFields.Visibility = _currentEntity == EntityType.Product ? Visibility.Visible : Visibility.Collapsed;
        PartnerFields.Visibility = _currentEntity == EntityType.Partner ? Visibility.Visible : Visibility.Collapsed;

        ExitEditMode();
        LoadData();
    }

    // â”€â”€â”€ Grid selection â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private void DataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isAdding || _isEditing) return;
        _selectedItem = DataGrid.SelectedItem;
        EditBtn.IsEnabled = _selectedItem != null;
        DeleteBtn.IsEnabled = _selectedItem != null;
        if (_selectedItem != null) PopulateForm();
    }

    // â”€â”€â”€ Form population / clearing â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private void PopulateForm()
    {
        ClearForm();
        switch (_currentEntity)
        {
            case EntityType.Location when _selectedItem is Location loc:
                LocCode.Text = loc.Code;
                LocZone.Text = loc.Zone;
                LocDesc.Text = loc.Description;
                break;
            case EntityType.Product when _selectedItem is Product p:
                ProdSku.Text = p.SKU;
                ProdName.Text = p.Name;
                ProdUnit.Text = p.Unit;
                ProdCategory.Text = p.Category;
                ProdReorder.Text = p.ReorderLevel.ToString();
                ProdActive.IsChecked = p.IsActive;
                break;
            case EntityType.Partner when _selectedItem is Partner p:
                PartName.Text = p.Name;
                PartType.SelectedIndex = p.Type == "Supplier" ? 1 : 0;
                PartPhone.Text = p.Phone;
                PartEmail.Text = p.Email;
                PartAddress.Text = p.Address;
                break;
        }
    }

    private void ClearForm()
    {
        LocCode.Clear(); LocZone.Clear(); LocDesc.Clear();
        ProdSku.Clear(); ProdName.Clear(); ProdUnit.Clear();
        ProdCategory.Clear(); ProdReorder.Clear(); ProdActive.IsChecked = true;
        PartName.Clear(); PartPhone.Clear(); PartEmail.Clear(); PartAddress.Clear();
        PartType.SelectedIndex = 0;
    }

    // â”€â”€â”€ CRUD button handlers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        _isAdding = true;
        _isEditing = false;
        ClearForm();
        DataGrid.IsEnabled = false;
        SetFormEnabled(true);
        ToggleActionButtons(editing: true);
    }

    private void EditBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedItem == null) return;
        _isEditing = true;
        _isAdding = false;
        DataGrid.IsEnabled = false;
        SetFormEnabled(true);
        ToggleActionButtons(editing: true);
    }

    private void DeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedItem == null) return;

        var name = _currentEntity switch
        {
            EntityType.Location => ((Location)_selectedItem).Code,
            EntityType.Product => ((Product)_selectedItem).SKU,
            EntityType.Partner => ((Partner)_selectedItem).Name,
            _ => "this record"
        };

        var result = MessageBox.Show(
            $"Delete \"{name}\"? This cannot be undone.",
            "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes) return;

        try
        {
            using var ctx = new WarehouseContext();
            switch (_currentEntity)
            {
                case EntityType.Location:
                    var loc = ctx.Locations.Find(((Location)_selectedItem).LocationId);
                    if (loc != null) { ctx.Locations.Remove(loc); }
                    break;
                case EntityType.Product:
                    var prod = ctx.Products.Find(((Product)_selectedItem).ProductId);
                    if (prod != null) { ctx.Products.Remove(prod); }
                    break;
                case EntityType.Partner:
                    var part = ctx.Partners.Find(((Partner)_selectedItem).PartnerId);
                    if (part != null) { ctx.Partners.Remove(part); }
                    break;
            }
            ctx.SaveChanges();
            LoadData();
        }
        catch (Exception ex) when (ex.InnerException is SqlException sqlEx &&
                                     (sqlEx.Number == 547 || sqlEx.Number == 2627))
        {
            MessageBox.Show(
                $"Cannot delete \"{name}\" â€” it is referenced by other records.\n" +
                "Remove or update dependent records first.",
                "Referential Integrity", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!ValidateForm())
        {
            MessageBox.Show("Please fill in all required fields.", "Validation",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var ctx = new WarehouseContext();

            if (_isAdding)
            {
                switch (_currentEntity)
                {
                    case EntityType.Location:
                        ctx.Locations.Add(new Location
                        {
                            Code = LocCode.Text.Trim(),
                            Zone = LocZone.Text.Trim(),
                            Description = LocDesc.Text.Trim()
                        });
                        break;
                    case EntityType.Product:
                        ctx.Products.Add(new Product
                        {
                            SKU = ProdSku.Text.Trim(),
                            Name = ProdName.Text.Trim(),
                            Unit = ProdUnit.Text.Trim(),
                            Category = ProdCategory.Text.Trim(),
                            ReorderLevel = int.TryParse(ProdReorder.Text.Trim(), out var rl) ? rl : 0,
                            IsActive = ProdActive.IsChecked == true
                        });
                        break;
                    case EntityType.Partner:
                        ctx.Partners.Add(new Partner
                        {
                            Name = PartName.Text.Trim(),
                            Type = ((ComboBoxItem)PartType.SelectedItem).Content.ToString()!,
                            Phone = PartPhone.Text.Trim(),
                            Email = PartEmail.Text.Trim(),
                            Address = PartAddress.Text.Trim()
                        });
                        break;
                }
            }
            else if (_isEditing && _selectedItem != null)
            {
                switch (_currentEntity)
                {
                    case EntityType.Location when _selectedItem is Location loc:
                        var dbLoc = ctx.Locations.Find(loc.LocationId);
                        if (dbLoc != null)
                        {
                            dbLoc.Code = LocCode.Text.Trim();
                            dbLoc.Zone = LocZone.Text.Trim();
                            dbLoc.Description = LocDesc.Text.Trim();
                        }
                        break;
                    case EntityType.Product when _selectedItem is Product prod:
                        var dbProd = ctx.Products.Find(prod.ProductId);
                        if (dbProd != null)
                        {
                            dbProd.SKU = ProdSku.Text.Trim();
                            dbProd.Name = ProdName.Text.Trim();
                            dbProd.Unit = ProdUnit.Text.Trim();
                            dbProd.Category = ProdCategory.Text.Trim();
                            dbProd.ReorderLevel = int.TryParse(ProdReorder.Text.Trim(), out var rl) ? rl : 0;
                            dbProd.IsActive = ProdActive.IsChecked == true;
                        }
                        break;
                    case EntityType.Partner when _selectedItem is Partner part:
                        var dbPart = ctx.Partners.Find(part.PartnerId);
                        if (dbPart != null)
                        {
                            dbPart.Name = PartName.Text.Trim();
                            dbPart.Type = ((ComboBoxItem)PartType.SelectedItem).Content.ToString()!;
                            dbPart.Phone = PartPhone.Text.Trim();
                            dbPart.Email = PartEmail.Text.Trim();
                            dbPart.Address = PartAddress.Text.Trim();
                        }
                        break;
                }
            }

            ctx.SaveChanges();
            ExitEditMode();
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Save failed: {ex.InnerException?.Message ?? ex.Message}",
                            "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        ExitEditMode();
        if (_selectedItem != null) PopulateForm();
        else ClearForm();
    }

    // â”€â”€â”€ Helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private bool ValidateForm()
    {
        return _currentEntity switch
        {
            EntityType.Location => !string.IsNullOrWhiteSpace(LocCode.Text),
            EntityType.Product => !string.IsNullOrWhiteSpace(ProdSku.Text) &&
                                   !string.IsNullOrWhiteSpace(ProdName.Text) &&
                                   !string.IsNullOrWhiteSpace(ProdUnit.Text),
            EntityType.Partner => !string.IsNullOrWhiteSpace(PartName.Text),
            _ => false
        };
    }

    private void SetFormEnabled(bool enabled)
    {
        LocCode.IsEnabled = enabled; LocZone.IsEnabled = enabled; LocDesc.IsEnabled = enabled;
        ProdSku.IsEnabled = enabled; ProdName.IsEnabled = enabled; ProdUnit.IsEnabled = enabled;
        ProdCategory.IsEnabled = enabled; ProdReorder.IsEnabled = enabled; ProdActive.IsEnabled = enabled;
        PartName.IsEnabled = enabled; PartType.IsEnabled = enabled;
        PartPhone.IsEnabled = enabled; PartEmail.IsEnabled = enabled; PartAddress.IsEnabled = enabled;
    }

    private void ToggleActionButtons(bool editing)
    {
        AddBtn.Visibility = editing ? Visibility.Collapsed : Visibility.Visible;
        EditBtn.Visibility = editing ? Visibility.Collapsed : Visibility.Visible;
        DeleteBtn.Visibility = editing ? Visibility.Collapsed : Visibility.Visible;
        SaveBtn.Visibility = editing ? Visibility.Visible : Visibility.Collapsed;
        CancelBtn.Visibility = editing ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ExitEditMode()
    {
        _isAdding = false;
        _isEditing = false;
        DataGrid.IsEnabled = true;
        SetFormEnabled(false);
        ToggleActionButtons(editing: false);
    }
}
