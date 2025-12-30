using System;
using System.Linq;
using System.Windows;
using PosApp.Models;

namespace PosApp.Views;

public partial class UserWindow : Window
{
    private readonly User _user;
    private readonly bool _isEdit;

    public UserWindow(User user, bool isEdit = false)
    {
        _user = user;
        _isEdit = isEdit;
        InitializeComponent();

        UsernameTextBox.Text = _user.Username;
        RoleComboBox.SelectedItem = RoleComboBox.Items
            .Cast<System.Windows.Controls.ComboBoxItem>()
            .FirstOrDefault(item => item.Content.ToString() == _user.Role) 
            ?? RoleComboBox.Items[0];

        if (_isEdit)
        {
            Title = "Edit User";
            // Leave password empty for edit - user can change it if needed
            PasswordHintTextBlock.Visibility = Visibility.Visible;
        }
        else
        {
            Title = "Add User";
            PasswordHintTextBlock.Visibility = Visibility.Collapsed;
        }
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(UsernameTextBox.Text))
        {
            MessageBox.Show("Please enter a username.", "POS",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!_isEdit && string.IsNullOrWhiteSpace(PasswordBox.Password))
        {
            MessageBox.Show("Please enter a password.", "POS",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // Check if username already exists (excluding current user if editing)
        if (PosApp.Data.UserRepository.UsernameExists(UsernameTextBox.Text.Trim(), _user.Id))
        {
            MessageBox.Show("Username already exists. Please choose a different username.", "POS",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _user.Username = UsernameTextBox.Text.Trim();
        
        // Only update password if it was changed (not empty)
        if (!string.IsNullOrWhiteSpace(PasswordBox.Password))
        {
            _user.PasswordHash = PasswordBox.Password; // Will be hashed in repository
        }

        var selectedRole = (RoleComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() ?? "Cashier";
        _user.Role = selectedRole;

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}

