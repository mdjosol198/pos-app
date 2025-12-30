using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using PosApp.Data;
using PosApp.Models;

namespace PosApp.Views;

public partial class ProductsView : UserControl
{
    private ObservableCollection<Product> _products = new();
    private ObservableCollection<Product> _allProducts = new();

    public ProductsView()
    {
        InitializeComponent();
        LoadProducts();
    }

    private void LoadProducts()
    {
        _allProducts = new ObservableCollection<Product>(ProductRepository.GetAll());
        _products = new ObservableCollection<Product>(_allProducts);
        ProductsDataGrid.ItemsSource = _products;
        UpdateProductCount();
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var searchText = SearchTextBox.Text?.Trim().ToLowerInvariant() ?? string.Empty;
        
        if (string.IsNullOrEmpty(searchText))
        {
            _products = new ObservableCollection<Product>(_allProducts);
        }
        else
        {
            var filtered = _allProducts.Where(p =>
                (p.Name?.ToLowerInvariant().Contains(searchText) ?? false) ||
                (p.Barcode?.ToLowerInvariant().Contains(searchText) ?? false) ||
                (p.Description?.ToLowerInvariant().Contains(searchText) ?? false)
            ).ToList();
            _products = new ObservableCollection<Product>(filtered);
        }
        
        ProductsDataGrid.ItemsSource = _products;
        UpdateProductCount();
    }

    private void UpdateProductCount()
    {
        var totalCount = _allProducts.Count;
        var filteredCount = _products.Count;
        
        if (filteredCount == totalCount)
        {
            TotalProductsTextBlock.Text = $"Total: {totalCount} product(s)";
        }
        else
        {
            TotalProductsTextBlock.Text = $"Showing: {filteredCount} of {totalCount} product(s)";
        }
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var product = new Product();
        if (ShowProductDialog(product))
        {
            ProductRepository.Save(product);
            LoadProducts();
            // Clear search after adding
            SearchTextBox.Clear();
        }
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (ProductsDataGrid.SelectedItem is not Product selected)
        {
            MessageBox.Show("Select a product first.", "POS", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var copy = new Product
        {
            Id = selected.Id,
            Name = selected.Name,
            Barcode = selected.Barcode,
            Price = selected.Price,
            Stock = selected.Stock
        };

        if (ShowProductDialog(copy))
        {
            ProductRepository.Save(copy);
            LoadProducts();
            // Re-apply search filter if there's text in the search box
            var searchText = SearchTextBox.Text?.Trim();
            if (!string.IsNullOrEmpty(searchText))
            {
                SearchTextBox_TextChanged(SearchTextBox, null);
            }
        }
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (ProductsDataGrid.SelectedItem is not Product selected)
        {
            MessageBox.Show("Select a product first.", "POS", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (MessageBox.Show($"Delete '{selected.Name}'?", "Confirm",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            ProductRepository.Delete(selected.Id);
            LoadProducts();
            // Re-apply search filter if there's text in the search box
            var searchText = SearchTextBox.Text?.Trim();
            if (!string.IsNullOrEmpty(searchText))
            {
                SearchTextBox_TextChanged(SearchTextBox, null);
            }
        }
    }

    private bool ShowProductDialog(Product product)
    {
        try
        {
            var window = new ProductWindow(product);
            return window.ShowDialog() == true;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error opening product window:\n{ex}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    private void Backup_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var products = ProductRepository.GetAll().ToList();
            if (products.Count == 0)
            {
                MessageBox.Show("No products to backup.", "POS",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Title = "Backup Products",
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                FileName = $"products_backup_{DateTime.Now:yyyyMMdd_HHmmss}.json"
            };

            if (dialog.ShowDialog() == true)
            {
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true
                };
                var json = JsonSerializer.Serialize(products, options);
                File.WriteAllText(dialog.FileName, json);

                MessageBox.Show($"Successfully backed up {products.Count} product(s) to:\n{dialog.FileName}",
                    "Backup Successful", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error backing up products:\n{ex.Message}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new OpenFileDialog
            {
                Title = "Restore Products",
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*"
            };

            if (dialog.ShowDialog() != true)
                return;

            var json = File.ReadAllText(dialog.FileName);
            var products = JsonSerializer.Deserialize<List<Product>>(json);

            if (products == null || products.Count == 0)
            {
                MessageBox.Show("The backup file is empty or invalid.", "POS",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"This will restore {products.Count} product(s) from the backup file.\n\n" +
                "Warning: This will add all products from the backup. Existing products will remain.\n\n" +
                "Do you want to continue?",
                "Confirm Restore",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            int successCount = 0;
            int errorCount = 0;

            foreach (var product in products)
            {
                try
                {
                    // Reset Id to 0 so it will be inserted as a new product
                    product.Id = 0;
                    ProductRepository.Save(product);
                    successCount++;
                }
                catch (Exception ex)
                {
                    errorCount++;
                    // Continue with other products even if one fails
                }
            }

            LoadProducts();

            var message = $"Restore completed.\n\n" +
                         $"Successfully restored: {successCount} product(s)";
            if (errorCount > 0)
            {
                message += $"\nErrors: {errorCount} product(s)";
            }

            MessageBox.Show(message, "Restore Complete",
                MessageBoxButton.OK,
                errorCount > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
        }
        catch (JsonException ex)
        {
            MessageBox.Show($"Error reading backup file. The file may be corrupted or in an invalid format.\n\n{ex.Message}",
                "Restore Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error restoring products:\n{ex.Message}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ResetAll_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var productCount = _products.Count;
            if (productCount == 0)
            {
                MessageBox.Show("There are no products to reset.", "POS",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                $"WARNING: This will permanently delete ALL {productCount} product(s) from the database.\n\n" +
                "This action cannot be undone.\n\n" +
                "Are you sure you want to continue?",
                "Confirm Reset All",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            ProductRepository.DeleteAll();
            LoadProducts();

            MessageBox.Show($"Successfully deleted all {productCount} product(s).",
                "Reset Complete", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error resetting products:\n{ex.Message}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ViewTrends_Click(object sender, RoutedEventArgs e)
    {
        if (ProductsDataGrid.SelectedItem is not Product selected)
        {
            MessageBox.Show("Please select a product first to view its sales trends.", "POS",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            var trendsWindow = new ProductSalesTrendWindow(selected.Name);
            trendsWindow.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error opening trends window:\n{ex.Message}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}


