using System.Windows;
using Microsoft.Data.SqlClient;
using RalseiWarehouse.Data;
using RalseiWarehouse.Models;

namespace RalseiWarehouse.Windows;

public partial class StaffManagementWindow : Window
{
    private Staff? _selected;
    private bool _isAdding;
    private bool _isEditing;

    public StaffManagementWindow()
    {
        InitializeComponent();
        LoadData();
    }

    private void LoadData()
    {
        using var ctx = new WarehouseContext();
        StaffGrid.ItemsSource = ctx.Staff.OrderBy(s => s.Username).ToList();
        _selected = null;
        EditBtn.IsEnabled = false;
        DeleteBtn.IsEnabled = false;
        ClearForm();
    }

    private void StaffGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_isAdding || _isEditing) return;
        _selected = StaffGrid.SelectedItem as Staff;
        EditBtn.IsEnabled = _selected != null;
        DeleteBtn.IsEnabled = _selected != null;
        if (_selected != null) PopulateForm();
    }

    private void PopulateForm()
    {
        if (_selected == null) return;
        UsernameBox.Text = _selected.Username;
        FullNameBox.Text = _selected.FullName;
        SetCombo(RoleCombo, _selected.Role);
        SetCombo(StatusCombo, _selected.Status);
    }

    private void ClearForm()
    {
        UsernameBox.Clear();
        FullNameBox.Clear();
        RoleCombo.SelectedIndex = 0;
        StatusCombo.SelectedIndex = 0;
    }

    private static void SetCombo(System.Windows.Controls.ComboBox combo, string value)
    {
        foreach (System.Windows.Controls.ComboBoxItem item in combo.Items)
        {
            if (item.Content.ToString() == value)
            {
                combo.SelectedItem = item;
                return;
            }
        }
        combo.SelectedIndex = 0;
    }

    private void SetFormEnabled(bool enabled)
    {
        UsernameBox.IsEnabled = enabled;
        FullNameBox.IsEnabled = enabled;
        RoleCombo.IsEnabled = enabled;
        StatusCombo.IsEnabled = enabled;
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
        StaffGrid.IsEnabled = true;
        SetFormEnabled(false);
        ToggleActionButtons(editing: false);
    }

    private void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        _isAdding = true;
        _isEditing = false;
        _selected = null;
        ClearForm();
        StaffGrid.IsEnabled = false;
        SetFormEnabled(true);
        ToggleActionButtons(editing: true);
        UsernameBox.Focus();
    }

    private void EditBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_selected == null) return;
        _isEditing = true;
        _isAdding = false;
        StaffGrid.IsEnabled = false;
        SetFormEnabled(true);
        ToggleActionButtons(editing: true);
    }

    private void DeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_selected == null) return;
        var result = MessageBox.Show(
            $"Delete \"{_selected.Username}\"? This cannot be undone.",
            "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes) return;

        try
        {
            using var ctx = new WarehouseContext();
            var staff = ctx.Staff.Find(_selected.StaffId);
            if (staff != null) ctx.Staff.Remove(staff);
            ctx.SaveChanges();
            LoadData();
        }
        catch (Exception ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number == 547)
        {
            MessageBox.Show(
                $"Cannot delete \"{_selected.Username}\" â€” they have records linked to them.\n" +
                "Set their status to Inactive instead.",
                "Referential Integrity", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(UsernameBox.Text) ||
            string.IsNullOrWhiteSpace(FullNameBox.Text))
        {
            MessageBox.Show("Username and Full Name are required.", "Validation",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var ctx = new WarehouseContext();

            if (_isAdding)
            {
                ctx.Staff.Add(new Staff
                {
                    Username = UsernameBox.Text.Trim(),
                    PasswordHash = "PASSWORD123",
                    FullName = FullNameBox.Text.Trim(),
                    Role = ((System.Windows.Controls.ComboBoxItem)RoleCombo.SelectedItem).Content.ToString()!,
                    Status = ((System.Windows.Controls.ComboBoxItem)StatusCombo.SelectedItem).Content.ToString()!
                });
            }
            else if (_isEditing && _selected != null)
            {
                var dbStaff = ctx.Staff.Find(_selected.StaffId);
                if (dbStaff != null)
                {
                    dbStaff.Username = UsernameBox.Text.Trim();
                    dbStaff.FullName = FullNameBox.Text.Trim();
                    dbStaff.Role = ((System.Windows.Controls.ComboBoxItem)RoleCombo.SelectedItem).Content.ToString()!;
                    dbStaff.Status = ((System.Windows.Controls.ComboBoxItem)StatusCombo.SelectedItem).Content.ToString()!;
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
        if (_selected != null) PopulateForm();
        else ClearForm();
    }
}
