using System.Windows;
using System.Windows.Controls;

namespace PosApp.Views;

public partial class MainWindow : Window
{
    private readonly string _username;
    private readonly string _role;

    public MainWindow(string username, string role)
    {
        _username = username;
        _role = role;
        InitializeComponent();
        UserTextBlock.Text = $"{_username} ({_role})";
        
        // Set up views that require username
        SalesTabItem.Content = new SalesView(_username);
        CashDrawerTabItem.Content = new CashDrawerView(_username);
        
        // Show Users tab only for Admin users
        if (_role == "Admin")
        {
            UsersTabItem.Visibility = Visibility.Visible;
        }
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        var login = new LoginWindow();
        login.Show();
        Close();
    }
}


