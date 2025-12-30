using System;
using System.Windows;
using System.Windows.Input;
using PosApp.Data;
using PosApp.Helpers;

namespace PosApp.Views;

public partial class CashDrawerOperationsWindow : Window
{
    private readonly string _username;

    public CashDrawerOperationsWindow(string username)
    {
        _username = username;
        InitializeComponent();
        LoadBalance();
        
        // Focus on deposit amount when window loads
        Loaded += (_, _) => DepositAmountTextBox.Focus();
    }

    private void LoadBalance()
    {
        try
        {
            var balance = CashDrawerRepository.GetCurrentBalance();
            BalanceTextBlock.Text = CurrencyHelper.FormatCurrency(balance);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading balance: {ex.Message}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void DepositButton_Click(object sender, RoutedEventArgs e)
    {
        if (!decimal.TryParse(DepositAmountTextBox.Text, out var amount) || amount <= 0)
        {
            MessageBox.Show("Please enter a valid amount greater than zero.", "POS", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var notes = DepositNotesTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(notes) || notes == "Notes (optional)")
        {
            notes = string.Empty;
        }

        var result = MessageBox.Show(
            $"Deposit {CurrencyHelper.FormatCurrency(amount)} to cash drawer?", 
            "Confirm Deposit", 
            MessageBoxButton.YesNo, 
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            CashDrawerRepository.RecordDeposit(amount, _username, notes);
            LoadBalance();
            DepositAmountTextBox.Clear();
            DepositNotesTextBox.Text = "Notes (optional)";
            DepositAmountTextBox.Focus();
            MessageBox.Show($"Deposit of {CurrencyHelper.FormatCurrency(amount)} recorded successfully.", "POS", 
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void DepositAmountTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            DepositButton_Click(sender, e);
            e.Handled = true;
        }
    }

    private void WithdrawButton_Click(object sender, RoutedEventArgs e)
    {
        if (!decimal.TryParse(WithdrawAmountTextBox.Text, out var amount) || amount <= 0)
        {
            MessageBox.Show("Please enter a valid amount greater than zero.", "POS", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var currentBalance = CashDrawerRepository.GetCurrentBalance();
        if (amount > currentBalance)
        {
            MessageBox.Show($"Insufficient funds. Current balance: {CurrencyHelper.FormatCurrency(currentBalance)}", "POS", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var notes = WithdrawNotesTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(notes) || notes == "Notes (optional)")
        {
            notes = string.Empty;
        }

        var result = MessageBox.Show(
            $"Withdraw {CurrencyHelper.FormatCurrency(amount)} from cash drawer?", 
            "Confirm Withdrawal", 
            MessageBoxButton.YesNo, 
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            CashDrawerRepository.RecordWithdrawal(amount, _username, notes);
            LoadBalance();
            WithdrawAmountTextBox.Clear();
            WithdrawNotesTextBox.Text = "Notes (optional)";
            WithdrawAmountTextBox.Focus();
            MessageBox.Show($"Withdrawal of {CurrencyHelper.FormatCurrency(amount)} recorded successfully.", "POS", 
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void WithdrawAllButton_Click(object sender, RoutedEventArgs e)
    {
        var currentBalance = CashDrawerRepository.GetCurrentBalance();
        if (currentBalance <= 0)
        {
            MessageBox.Show("Cash drawer is empty.", "POS", 
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show(
            $"Withdraw all {CurrencyHelper.FormatCurrency(currentBalance)} from cash drawer?\n\nThis will reset the drawer balance to zero.", 
            "Confirm Withdrawal", 
            MessageBoxButton.YesNo, 
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            var notes = WithdrawNotesTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(notes) || notes == "Notes (optional)")
            {
                notes = "Full withdrawal";
            }

            CashDrawerRepository.RecordWithdrawal(currentBalance, _username, notes);
            LoadBalance();
            WithdrawAmountTextBox.Clear();
            WithdrawNotesTextBox.Text = "Notes (optional)";
            WithdrawAmountTextBox.Focus();
            MessageBox.Show($"Withdrawal of {CurrencyHelper.FormatCurrency(currentBalance)} recorded successfully.", "POS", 
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void WithdrawAmountTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            WithdrawButton_Click(sender, e);
            e.Handled = true;
        }
    }
}

