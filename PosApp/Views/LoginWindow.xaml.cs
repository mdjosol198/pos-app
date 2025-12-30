using System;
using System.Threading.Tasks;
using System.Windows;
using PosApp.Data;
using PosApp.Helpers;

namespace PosApp.Views;

public partial class LoginWindow : Window
{
    private bool _isInitialized = false;

    public LoginWindow()
    {
        var windowStartTime = System.Diagnostics.Stopwatch.StartNew();
        
        // Show UI immediately - don't block on initialization
        InitializeComponent();
        var afterInitComponent = windowStartTime.ElapsedMilliseconds;
        Logger.Log($"LoginWindow: XAML initialized in {afterInitComponent}ms - window shown");
        
        // Disable login button until initialization completes
        if (FindName("LoginButton") is System.Windows.Controls.Button loginBtn) { loginBtn.IsEnabled = false; }
        UsernameTextBox.IsEnabled = false;
        PasswordBox.IsEnabled = false;
        
        // Initialize asynchronously in background
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        var initStartTime = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            Logger.Log("LoginWindow: Starting background initialization...");
            
            // Run database initialization on background thread
            await Task.Run(() =>
            {
                var dbStartTime = System.Diagnostics.Stopwatch.StartNew();
                Logger.Log("LoginWindow: Initializing database...");
                DatabaseInitializer.Initialize();
                Logger.Log($"LoginWindow: Database initialized in {dbStartTime.ElapsedMilliseconds}ms");
            });
            
            // Re-enable UI on UI thread
            Dispatcher.Invoke(() =>
            {
                if (FindName("LoginButton") is System.Windows.Controls.Button loginBtn) { loginBtn.IsEnabled = true; }
                UsernameTextBox.IsEnabled = true;
                PasswordBox.IsEnabled = true;
                _isInitialized = true;
                Logger.Log("LoginWindow: Initialization complete - UI enabled");
            });
        }
        catch (Exception ex)
        {
            Logger.LogError("LoginWindow: Error during background initialization", ex);
            
            Dispatcher.Invoke(() =>
            {
                var errorMsg = $"Error initializing application:\n\n{ex.Message}\n\n" +
                              $"Full error details have been written to:\n{Logger.GetLogPath()}\n\n" +
                              "Please check the log file for more information.";
                
                MessageBox.Show(errorMsg, "POS - Initialization Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                
                Close();
            });
        }
    }

    private void Login_Click(object sender, RoutedEventArgs e)
    {
        // Prevent login if not initialized
        if (!_isInitialized)
        {
            ErrorTextBlock.Text = "Please wait for initialization to complete...";
            ErrorTextBlock.Visibility = Visibility.Visible;
            return;
        }

        try
        {
            var username = UsernameTextBox.Text.Trim();
            var password = PasswordBox.Password;

            if (AuthService.ValidateUser(username, password, out var role))
            {
                var mainWindow = new MainWindow(username, role);
                mainWindow.Show();
                Close();
            }
            else
            {
                ErrorTextBlock.Text = "Invalid username or password.";
                ErrorTextBlock.Visibility = Visibility.Visible;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error during login:\n{ex}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
