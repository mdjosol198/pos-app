using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using PosApp.Data;
using PosApp.Models;

namespace PosApp.Views;

public partial class UsersView : UserControl
{
    private ObservableCollection<User> _users = new();

    public UsersView()
    {
        InitializeComponent();
        LoadUsers();
    }

    private void LoadUsers()
    {
        _users = new ObservableCollection<User>(UserRepository.GetAll());
        UsersDataGrid.ItemsSource = _users;
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var user = new User { Role = "Cashier" };
        if (ShowUserDialog(user))
        {
            try
            {
                UserRepository.Save(user, user.PasswordHash); // PasswordHash will contain the new password
                LoadUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving user: {ex.Message}", "POS", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (UsersDataGrid.SelectedItem is not User selected)
        {
            MessageBox.Show("Select a user first.", "POS", 
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var copy = new User
        {
            Id = selected.Id,
            Username = selected.Username,
            PasswordHash = selected.PasswordHash,
            Role = selected.Role
        };

        if (ShowUserDialog(copy, isEdit: true))
        {
            try
            {
                // If password was changed, use the new password from PasswordHash field
                // Otherwise, pass null to keep existing password
                var newPassword = copy.PasswordHash != selected.PasswordHash ? copy.PasswordHash : null;
                UserRepository.Save(copy, newPassword);
                LoadUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating user: {ex.Message}", "POS", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (UsersDataGrid.SelectedItem is not User selected)
        {
            MessageBox.Show("Select a user first.", "POS", 
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (MessageBox.Show($"Delete user '{selected.Username}'?", "Confirm Delete", 
            MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            try
            {
                UserRepository.Delete(selected.Id);
                LoadUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error deleting user: {ex.Message}", "POS", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private bool ShowUserDialog(User user, bool isEdit = false)
    {
        var dialog = new UserWindow(user, isEdit);
        return dialog.ShowDialog() == true;
    }
}

