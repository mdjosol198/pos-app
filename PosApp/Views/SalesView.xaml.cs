using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PosApp.Data;
using PosApp.Models;
using PosApp.Helpers;

namespace PosApp.Views;

public partial class SalesView : UserControl
{
    private ObservableCollection<Product> _products = new();
    private ObservableCollection<CartItem> _cart = new();
    private readonly string _username;

    public SalesView(string username = "")
    {
        _username = username;
        InitializeComponent();
        PreviewKeyDown += SalesView_PreviewKeyDown;
        LoadProducts();
        CartDataGrid.ItemsSource = _cart;
        Loaded += (_, _) => BarcodeTextBox.Focus();
    }

    private void LoadProducts()
    {
        _products = new ObservableCollection<Product>(ProductRepository.GetAll());
        ProductsListView.ItemsSource = _products;
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        LoadProducts();
        // Re-apply search filter if there's text in the search box
        var searchText = SearchTextBox.Text.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(searchText))
        {
            ProductsListView.ItemsSource = _products
                .Where(p => p.Name.ToLowerInvariant().Contains(searchText))
                .ToList();
        }
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var text = SearchTextBox.Text.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(text))
        {
            ProductsListView.ItemsSource = _products;
        }
        else
        {
            ProductsListView.ItemsSource = _products
                .Where(p => p.Name.ToLowerInvariant().Contains(text))
                .ToList();
        }
    }

    private void ProductsListView_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (ProductsListView.SelectedItem is Product selectedProduct)
        {
            // Get the product from _products collection to ensure we have the latest data
            var product = _products.FirstOrDefault(p => p.Id == selectedProduct.Id);
            if (product == null)
                return;

            var existing = _cart.FirstOrDefault(c => c.ProductId == product.Id);
            if (existing != null)
            {
                existing.Quantity += 1;
            }
            else
            {
                _cart.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Description = product.Description ?? string.Empty,
                    UnitOfMeasure = product.UnitOfMeasure ?? string.Empty,
                    UnitPrice = product.Price,
                    Quantity = 1
                });
            }

            CartDataGrid.Items.Refresh();
            UpdateTotals();
        }
    }

    private void BarcodeTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        // Clean the barcode: remove whitespace, newlines, carriage returns
        var code = BarcodeTextBox.Text.Trim().Replace("\r", "").Replace("\n", "").Trim();
        if (string.IsNullOrEmpty(code))
            return;

        // First try to match by barcode (trimming both sides and normalizing for comparison)
        var product = _products.FirstOrDefault(p => 
        {
            if (string.IsNullOrWhiteSpace(p.Barcode))
                return false;
            
            var productBarcode = p.Barcode.Trim().Replace("\r", "").Replace("\n", "").Trim();
            return string.Equals(productBarcode, code, StringComparison.OrdinalIgnoreCase);
        });
        
        // If not found by barcode, try to match by product name as fallback
        if (product == null)
        {
            product = _products.FirstOrDefault(p => 
                string.Equals(p.Name.Trim(), code, StringComparison.OrdinalIgnoreCase));
        }
        
        if (product == null)
        {
            // Show dialog asking if user wants to register the product
            var message = $"Product not found for barcode: {code}\n\nWould you like to register this product now?";
            var result = MessageBox.Show(message, "Product Not Found", 
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            
            if (result == MessageBoxResult.Yes)
            {
                // Navigate to Products tab and open product registration
                NavigateToProductRegistration(code);
            }
            
            BarcodeTextBox.Clear();
            return;
        }

        var existing = _cart.FirstOrDefault(c => c.ProductId == product.Id);
        if (existing != null)
        {
            existing.Quantity += 1;
        }
        else
        {
            _cart.Add(new CartItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Description = product.Description ?? string.Empty,
                UnitOfMeasure = product.UnitOfMeasure ?? string.Empty,
                UnitPrice = product.Price,
                Quantity = 1
            });
        }

        CartDataGrid.Items.Refresh();
        UpdateTotals();
        BarcodeTextBox.Clear();
    }

    private void SalesView_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        // F2 or Shift+Enter → focus cash input
        var isShiftEnter = e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
        if (e.Key == Key.F2 || isShiftEnter)
        {
            CashTextBox.Focus();
            CashTextBox.SelectAll();
            e.Handled = true;
        }
    }

    private void UpdateTotals()
    {
        var subtotal = _cart.Sum(c => c.LineTotal);
        var total = subtotal;

        TotalTextBlock.Text = CurrencyHelper.FormatCurrency(total);
    }

    private void CompleteSale_Click(object sender, RoutedEventArgs e)
    {
        if (_cart.Count == 0)
        {
            MessageBox.Show("Cart is empty.", "POS", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var subtotal = _cart.Sum(c => c.LineTotal);
        var total = subtotal;

        if (!decimal.TryParse(CashTextBox.Text, out var cash))
        {
            MessageBox.Show("Enter a valid cash amount.", "POS", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (cash < total)
        {
            MessageBox.Show("Cash is not enough to cover total.", "POS", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            SalesRepository.CreateSale(_cart.ToList(), _username);
            
            // Record sale to cash drawer
            if (!string.IsNullOrWhiteSpace(_username))
            {
                CashDrawerRepository.RecordSale(total, _username);
            }
            
            var change = cash - total;
            ChangeTextBlock.Text = CurrencyHelper.FormatCurrency(change);
            MessageBox.Show($"Sale completed.\nChange: {CurrencyHelper.FormatCurrency(change)}", "POS", MessageBoxButton.OK, MessageBoxImage.Information);
            _cart.Clear();
            CartDataGrid.Items.Refresh();
            UpdateTotals();
            CashTextBox.Clear();
            LoadProducts();
            // After completing the sale, return focus to barcode input for the next transaction
            BarcodeTextBox.Focus();
        }
        catch (System.Exception ex)
        {
            MessageBox.Show($"Error completing sale: {ex.Message}", "POS", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CashTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            CompleteSale_Click(sender, e);
            e.Handled = true;
        }
    }

    private void CancelSale_Click(object sender, RoutedEventArgs e)
    {
        if (_cart.Count == 0 && string.IsNullOrWhiteSpace(CashTextBox.Text))
        {
            BarcodeTextBox.Focus();
            return;
        }

        var result = MessageBox.Show("Cancel current transaction?", "POS",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes)
            return;

        _cart.Clear();
        CartDataGrid.Items.Refresh();
        CashTextBox.Clear();
        ChangeTextBlock.Text = CurrencyHelper.FormatCurrency(0);
        UpdateTotals();
        BarcodeTextBox.Focus();
    }

    private void NavigateToProductRegistration(string barcode = "")
    {
        try
        {
            // Find the parent window
            var parentWindow = Window.GetWindow(this);
            if (parentWindow == null)
            {
                MessageBox.Show("Please navigate to the Products tab to register the product.", "POS",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // Find the TabControl by name
            var tabControl = FindVisualChildByName<TabControl>(parentWindow, "MainTabControl");
            if (tabControl == null)
            {
                // Fallback: find any TabControl
                tabControl = FindVisualChild<TabControl>(parentWindow);
            }

            if (tabControl != null && tabControl.Items.Count > 1)
            {
                // Switch to Products tab (index 1)
                tabControl.SelectedIndex = 1;
                
                // If barcode is provided, open product registration dialog with barcode pre-filled
                if (!string.IsNullOrWhiteSpace(barcode))
                {
                    // Small delay to ensure ProductsView is loaded
                    Dispatcher.BeginInvoke(new System.Action(() =>
                    {
                        OpenProductRegistrationWithBarcode(barcode);
                    }), System.Windows.Threading.DispatcherPriority.Loaded);
                }
            }
            else
            {
                MessageBox.Show("Please navigate to the Products tab to register the product.", "POS",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error navigating to product registration: {ex.Message}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static T FindVisualChildByName<T>(DependencyObject parent, string name) where T : FrameworkElement
    {
        if (parent == null) return null;
        
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T result && result.Name == name)
            {
                return result;
            }
            var childOfChild = FindVisualChildByName<T>(child, name);
            if (childOfChild != null)
            {
                return childOfChild;
            }
        }
        return null;
    }

    private void OpenProductRegistrationWithBarcode(string barcode)
    {
        try
        {
            var product = new Product { Barcode = barcode };
            var window = new ProductWindow(product);
            if (window.ShowDialog() == true)
            {
                ProductRepository.Save(product);
                LoadProducts(); // Refresh product list
                
                // Try to add the newly created product to cart
                var newProduct = _products.FirstOrDefault(p => p.Barcode == barcode);
                if (newProduct != null)
                {
                    var existing = _cart.FirstOrDefault(c => c.ProductId == newProduct.Id);
                    if (existing != null)
                    {
                        existing.Quantity += 1;
                    }
                    else
                    {
                        _cart.Add(new CartItem
                        {
                            ProductId = newProduct.Id,
                            ProductName = newProduct.Name,
                            Description = newProduct.Description ?? string.Empty,
                            UnitOfMeasure = newProduct.UnitOfMeasure ?? string.Empty,
                            UnitPrice = newProduct.Price,
                            Quantity = 1
                        });
                    }
                    CartDataGrid.Items.Refresh();
                    UpdateTotals();
                }
                
                // Switch back to Sales tab
                var parentWindow = Window.GetWindow(this);
                if (parentWindow != null)
                {
                    var tabControl = FindVisualChildByName<TabControl>(parentWindow, "MainTabControl");
                    if (tabControl == null)
                    {
                        tabControl = FindVisualChild<TabControl>(parentWindow);
                    }
                    if (tabControl != null && tabControl.Items.Count > 0)
                    {
                        tabControl.SelectedIndex = 0; // Sales tab
                    }
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error opening product registration: {ex.Message}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        if (parent == null) return null;
        
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T result)
            {
                return result;
            }
            var childOfChild = FindVisualChild<T>(child);
            if (childOfChild != null)
            {
                return childOfChild;
            }
        }
        return null;
    }
}


