using System;
using System.Windows;
using System.Windows.Controls;
using PosApp.Data;
using PosApp.Helpers;

namespace PosApp.Views;

public partial class CashDrawerView : UserControl
{
    private readonly string _username;

    public CashDrawerView(string username)
    {
        _username = username;
        InitializeComponent();
        
        // Load data after component is initialized
        Loaded += (_, _) => LoadData();
        IsVisibleChanged += (_, e) =>
        {
            if ((bool)e.NewValue)
            {
                LoadData();
            }
        };
    }

    private void LoadData()
    {
        if (BalanceTextBlock == null)
            return;

        try
        {
            var balance = CashDrawerRepository.GetCurrentBalance();
            BalanceTextBlock.Text = CurrencyHelper.FormatCurrency(balance);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading cash drawer data: {ex.Message}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OpenOperationsButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var operationsWindow = new CashDrawerOperationsWindow(_username);
            operationsWindow.Owner = Window.GetWindow(this);
            operationsWindow.ShowDialog();
            // Refresh balance after operations window closes
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error opening cash drawer operations: {ex.Message}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ViewTransactionHistoryButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var historyWindow = new TransactionHistoryWindow();
            historyWindow.Owner = Window.GetWindow(this);
            historyWindow.ShowDialog();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error opening transaction history: {ex.Message}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}

