using System.Windows;
using RalseiWarehouse.Data;

namespace RalseiWarehouse.Windows;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        PasswordBox.KeyDown += (s, e) =>
        {
            if (e.Key == System.Windows.Input.Key.Enter) TryLogin();
        };
        UsernameBox.KeyDown += (s, e) =>
        {
            if (e.Key == System.Windows.Input.Key.Enter) TryLogin();
        };
    }

    private void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        TryLogin();
    }

    private void TryLogin()
    {
        var username = UsernameBox.Text.Trim();
        var password = PasswordBox.Password.Trim();

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            ErrorText.Text = "Please enter both username and password.";
            return;
        }

        using var context = new WarehouseContext();
        var user = context.Staff.FirstOrDefault(s =>
            s.Username == username && s.PasswordHash == password);

        if (user == null)
        {
            ErrorText.Text = "Invalid username or password.";
            return;
        }

        Session.CurrentUser = user;
        NavigateByRole();
    }

    private void NavigateByRole()
    {
        Window nextWindow;
        switch (Session.CurrentUser!.Role)
        {
            case "Admin":
                nextWindow = new AdminWindow();
                break;
            case "Manager":
                nextWindow = new ManagerWindow();
                break;
            case "Worker":
                nextWindow = new WorkerWindow();
                break;
            default:
                ErrorText.Text = $"Unknown role: {Session.CurrentUser.Role}";
                return;
        }

        nextWindow.Show();
        Close();
    }
}
