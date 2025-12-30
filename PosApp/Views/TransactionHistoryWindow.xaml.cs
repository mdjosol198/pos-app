using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using Microsoft.Win32;
using PosApp.Data;
using PosApp.Helpers;
using PosApp.Models;

namespace PosApp.Views;

public partial class TransactionHistoryWindow : Window
{
    private ObservableCollection<CashDrawerTransaction> _transactions = new();
    private ObservableCollection<SaleItem> _saleItems = new();

    public TransactionHistoryWindow()
    {
        InitializeComponent();
        ProductsDataGrid.ItemsSource = _saleItems;
        LoadData();
    }

    private void LoadData()
    {
        try
        {
            var transactions = CashDrawerRepository.GetAllTransactions().ToList();
            _transactions = new ObservableCollection<CashDrawerTransaction>(transactions);
            TransactionsDataGrid.ItemsSource = _transactions;
            TransactionsDataGrid.Items.Refresh();
            
            // Clear products when reloading
            _saleItems.Clear();
            ProductsDataGrid.Items.Refresh();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading transaction history: {ex.Message}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void TransactionsDataGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (TransactionsDataGrid.SelectedItem is not CashDrawerTransaction selectedTransaction)
        {
            _saleItems.Clear();
            ProductsDataGrid.Items.Refresh();
            return;
        }

        // Only show products for Sale transactions
        if (selectedTransaction.TransactionType != "Sale")
        {
            _saleItems.Clear();
            ProductsDataGrid.Items.Refresh();
            return;
        }

        try
        {
            // Find the matching Sale for this transaction
            var saleId = SalesRepository.FindSaleIdForTransaction(
                selectedTransaction.Date,
                selectedTransaction.Time,
                selectedTransaction.Amount);

            if (saleId.HasValue)
            {
                // Load sale items for this sale
                var items = SalesRepository.GetSaleItemsBySaleId(saleId.Value).ToList();
                _saleItems.Clear();
                foreach (var item in items)
                {
                    _saleItems.Add(item);
                }
                ProductsDataGrid.Items.Refresh();
            }
            else
            {
                // No matching sale found
                _saleItems.Clear();
                ProductsDataGrid.Items.Refresh();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading transaction products: {ex.Message}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            _saleItems.Clear();
            ProductsDataGrid.Items.Refresh();
        }
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        LoadData();
    }

    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        if (_transactions == null || _transactions.Count == 0)
        {
            MessageBox.Show("There is no data to export.", "POS",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Export Cash Drawer Transactions to Excel",
            Filter = "Excel CSV (*.csv)|*.csv",
            FileName = $"cash_drawer_transactions_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("Date,Time,Transaction Type,Amount,Username,Notes");
            foreach (var transaction in _transactions)
            {
                var line = string.Join(",",
                    transaction.Date,
                    transaction.Time,
                    transaction.TransactionType,
                    transaction.Amount.ToString("N2"), // Format as number without currency symbol for CSV
                    transaction.Username,
                    $"\"{transaction.Notes.Replace("\"", "\"\"")}\""); // Escape quotes in CSV
                sb.AppendLine(line);
            }

            File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show("Export completed.\nYou can open the CSV file in Excel.", "POS",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error exporting data:\n{ex.Message}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}

