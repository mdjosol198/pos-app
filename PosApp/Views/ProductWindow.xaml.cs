using System;
using System.Windows;
using PosApp.Models;

namespace PosApp.Views;

public partial class ProductWindow : Window
{
    private readonly Product _product;

    public ProductWindow(Product product)
    {
        _product = product;
        InitializeComponent();

        NameTextBox.Text = _product.Name;
        DescriptionTextBox.Text = _product.Description;
        BarcodeTextBox.Text = _product.Barcode;
        UmTextBox.Text = _product.UnitOfMeasure;
        PriceTextBox.Text = _product.Price == 0 ? string.Empty : _product.Price.ToString("0.00");
        StockTextBox.Text = _product.Stock == 0 ? string.Empty : _product.Stock.ToString();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameTextBox.Text) ||
            !decimal.TryParse(PriceTextBox.Text, out var price) ||
            !int.TryParse(StockTextBox.Text, out var stock))
        {
            MessageBox.Show("Please enter valid Name, Price and Stock.", "POS",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _product.Name = NameTextBox.Text.Trim();
        _product.Description = DescriptionTextBox.Text.Trim();
        _product.Barcode = BarcodeTextBox.Text.Trim();
        _product.UnitOfMeasure = UmTextBox.Text.Trim();
        _product.Price = price;
        _product.Stock = stock;

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}


