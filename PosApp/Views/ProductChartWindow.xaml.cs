using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PosApp.Data;
using PosApp.Helpers;

namespace PosApp.Views;

public partial class ProductChartWindow : Window
{
    private DateTime _fromDate;
    private DateTime _toDateExclusive;
    private bool _isInitialized = false;

    public ProductChartWindow(DateTime fromDate, DateTime toDateExclusive)
    {
        _fromDate = fromDate;
        _toDateExclusive = toDateExclusive;
        InitializeComponent();
        
        // Wait for window to be fully loaded and sized before drawing
        Loaded += (_, _) =>
        {
            // Use Dispatcher to ensure layout is complete
            Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    _isInitialized = true;
                    DrawChart();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error drawing chart: {ex.Message}\n\nStack trace: {ex.StackTrace}", "Error", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        };
    }

    private void TopProductsComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Don't draw chart during initialization
        if (!_isInitialized)
            return;
            
        try
        {
            DrawChart();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error updating chart: {ex.Message}", "Error", 
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ViewTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Don't draw chart during initialization
        if (!_isInitialized)
            return;
            
        try
        {
            DrawChart();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error updating chart: {ex.Message}", "Error", 
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            DrawChart();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error refreshing chart: {ex.Message}", "Error", 
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void DrawChart()
    {
        if (ChartCanvas == null)
            return;
            
        ChartCanvas.Children.Clear();

        // Check if showing quantity or revenue
        var viewType = (ViewTypeComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Quantity";
        var isRevenueView = viewType == "Revenue (₱)";

        // Get data based on view type
        List<(string ProductName, DateTime Date, decimal Value)> points;
        try
        {
            if (isRevenueView)
            {
                var revenueData = SalesRepository.GetProductDailyRevenue(_fromDate, _toDateExclusive);
                points = revenueData.Select(r => (r.ProductName, r.Date, r.Revenue)).ToList();
            }
            else
            {
                var quantityData = SalesRepository.GetProductDailyTotals(_fromDate, _toDateExclusive);
                points = quantityData.Select(q => (q.ProductName, q.Date, q.Quantity)).ToList();
            }
        }
        catch (Exception ex)
        {
            var errorText = new TextBlock
            {
                Text = $"Error loading data: {ex.Message}",
                FontSize = 14,
                Foreground = Brushes.Red
            };
            Canvas.SetLeft(errorText, 50);
            Canvas.SetTop(errorText, 50);
            ChartCanvas.Children.Add(errorText);
            return;
        }
        
        if (points.Count == 0)
        {
            var noDataText = new TextBlock
            {
                Text = "No data available for the selected date range.",
                FontSize = 14,
                Foreground = Brushes.Gray
            };
            Canvas.SetLeft(noDataText, 100);
            Canvas.SetTop(noDataText, 100);
            ChartCanvas.Children.Add(noDataText);
            return;
        }

        // Filter by top products if selected
        var selectedOption = (TopProductsComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "All Products";
        if (selectedOption == "Top 5" || selectedOption == "Top 10")
        {
            var topN = selectedOption == "Top 5" ? 5 : 10;
            var productTotals = points
                .GroupBy(p => p.ProductName)
                .Select(g => new { ProductName = g.Key, TotalValue = g.Sum(p => p.Value) })
                .OrderByDescending(x => x.TotalValue)
                .Take(topN)
                .Select(x => x.ProductName)
                .ToHashSet();

            points = points.Where(p => productTotals.Contains(p.ProductName)).ToList();
        }

        var dates = points.Select(p => p.Date.Date).Distinct().OrderBy(d => d).ToList();
        var products = points.Select(p => p.ProductName).Distinct().OrderBy(n => n).ToList();

        if (products.Count == 0)
        {
            var noDataText = new TextBlock
            {
                Text = "No products found for the selected filter.",
                FontSize = 14,
                Foreground = Brushes.Gray
            };
            Canvas.SetLeft(noDataText, 100);
            Canvas.SetTop(noDataText, 100);
            ChartCanvas.Children.Add(noDataText);
            return;
        }

        var maxValue = points.Max(p => p.Value);
        if (maxValue <= 0) maxValue = 1;

        // Round maxValue to a nice number for better y-axis scaling
        var niceMax = Math.Ceiling((double)maxValue);
        if (niceMax <= 5)
        {
            niceMax = 5;
        }
        else if (niceMax <= 10)
        {
            niceMax = 10;
        }
        else if (niceMax <= 20)
        {
            niceMax = 20;
        }
        else if (niceMax <= 50)
        {
            niceMax = 50;
        }
        else
        {
            // Round up to nearest 10
            niceMax = Math.Ceiling(niceMax / 10) * 10;
        }

        var width = ChartCanvas.ActualWidth;
        var height = ChartCanvas.ActualHeight;
        
        // If canvas not sized yet, wait for it
        if (width <= 0 || height <= 0)
        {
            // Force a layout update
            ChartCanvas.UpdateLayout();
            width = ChartCanvas.ActualWidth;
            height = ChartCanvas.ActualHeight;
            
            if (width <= 0 || height <= 0)
            {
                // Still not sized, wait for loaded event
                ChartCanvas.Loaded -= ChartCanvas_Loaded;
                ChartCanvas.Loaded += ChartCanvas_Loaded;
                return;
            }
        }

        var leftMargin = 50.0;
        var rightMargin = 10.0;
        var bottomMargin = 40.0;
        var topMargin = 50.0; // Room for legend at top

        var usableWidth = width - leftMargin - rightMargin;
        var usableHeight = height - topMargin - bottomMargin;
        if (usableWidth <= 0) usableWidth = width;
        if (usableHeight <= 0) usableHeight = height;

        var stepX = dates.Count > 1 ? usableWidth / (dates.Count - 1) : 0;

        // Colors for up to several products
        var colors = new[]
        {
            Color.FromRgb(244, 67, 54),   // Red
            Color.FromRgb(33, 150, 243),   // Blue
            Color.FromRgb(76, 175, 80),   // Green
            Color.FromRgb(255, 193, 7),   // Yellow
            Color.FromRgb(156, 39, 176),   // Purple
            Color.FromRgb(0, 188, 212),    // Cyan
            Color.FromRgb(255, 152, 0),    // Orange
            Color.FromRgb(233, 30, 99),    // Pink
            Color.FromRgb(121, 85, 72),    // Brown
            Color.FromRgb(63, 81, 181)     // Indigo
        };

        // Draw axes
        var xAxis = new Line
        {
            X1 = leftMargin,
            Y1 = height - bottomMargin,
            X2 = width - rightMargin,
            Y2 = height - bottomMargin,
            Stroke = Brushes.Gray,
            StrokeThickness = 1
        };
        ChartCanvas.Children.Add(xAxis);

        var yAxis = new Line
        {
            X1 = leftMargin,
            Y1 = topMargin,
            X2 = leftMargin,
            Y2 = height - bottomMargin,
            Stroke = Brushes.Gray,
            StrokeThickness = 1
        };
        ChartCanvas.Children.Add(yAxis);

        // Y-axis tick marks and labels with even spacing
        var numYTicks = 5;
        for (int i = 0; i <= numYTicks; i++)
        {
            var tickValue = niceMax * i / numYTicks;
            var y = topMargin + (double)(1 - i / (double)numYTicks) * usableHeight;
            
            // Tick mark
            var tick = new Line
            {
                X1 = leftMargin,
                Y1 = y,
                X2 = leftMargin - 4,
                Y2 = y,
                Stroke = Brushes.Gray,
                StrokeThickness = 1
            };
            ChartCanvas.Children.Add(tick);
            
            // Tick label - show as integer or currency
            var tickLabel = new TextBlock
            {
                Text = isRevenueView ? CurrencyHelper.FormatCurrency((decimal)tickValue) : ((int)Math.Round(tickValue)).ToString(),
                FontSize = 10,
                TextAlignment = TextAlignment.Right,
                Width = isRevenueView ? 60 : 40
            };
            Canvas.SetLeft(tickLabel, leftMargin - (isRevenueView ? 65 : 45));
            Canvas.SetTop(tickLabel, y - 8);
            ChartCanvas.Children.Add(tickLabel);
        }

        // X-axis tick labels (dates)
        for (int i = 0; i < dates.Count; i++)
        {
            var x = leftMargin + (dates.Count == 1 ? usableWidth / 2 : i * stepX);
            var tick = new Line
            {
                X1 = x,
                Y1 = height - bottomMargin,
                X2 = x,
                Y2 = height - bottomMargin + 4,
                Stroke = Brushes.Gray,
                StrokeThickness = 1
            };
            ChartCanvas.Children.Add(tick);

            var label = new TextBlock
            {
                Text = dates[i].ToString("MM-dd"),
                FontSize = 10,
                TextAlignment = TextAlignment.Center,
                Width = 50
            };
            Canvas.SetLeft(label, x - 25);
            Canvas.SetTop(label, height - bottomMargin + 6);
            ChartCanvas.Children.Add(label);
        }

        // Y-axis label
        var yAxisLabel = new TextBlock
        {
            Text = isRevenueView ? "Revenue (₱)" : "Quantity sold",
            FontSize = 12,
            FontWeight = FontWeights.Bold,
            RenderTransform = new RotateTransform(-90)
        };
        Canvas.SetLeft(yAxisLabel, 8);
        Canvas.SetTop(yAxisLabel, height / 2);
        ChartCanvas.Children.Add(yAxisLabel);

        // X-axis label
        var xAxisLabel = new TextBlock
        {
            Text = "Date",
            FontSize = 12,
            FontWeight = FontWeights.Bold
        };
        Canvas.SetLeft(xAxisLabel, width / 2 - 20);
        Canvas.SetTop(xAxisLabel, height - 20);
        ChartCanvas.Children.Add(xAxisLabel);

        // Draw legend at the top
        var legendY = 10.0;
        var legendX = leftMargin + 10.0;
        var legendLineHeight = 20;
        var legendItemsPerRow = Math.Min(5, products.Count);
        var legendRowWidth = legendItemsPerRow > 0 ? (width - leftMargin - rightMargin - 20) / legendItemsPerRow : 0;

        // Plot a line per product
        for (int pIndex = 0; pIndex < products.Count; pIndex++)
        {
            var productName = products[pIndex];
            var color = colors[pIndex % colors.Length];
            var brush = new SolidColorBrush(color);

            var polyline = new Polyline
            {
                Stroke = brush,
                StrokeThickness = 2.5
            };

            for (int i = 0; i < dates.Count; i++)
            {
                var date = dates[i];
                var value = points
                    .Where(pt => pt.ProductName == productName && pt.Date.Date == date)
                    .Sum(pt => pt.Value);

                var x = leftMargin + (dates.Count == 1 ? usableWidth / 2 : i * stepX);
                var y = topMargin + (double)(1 - (double)value / niceMax) * usableHeight;

                polyline.Points.Add(new System.Windows.Point(x, y));

                if (value > 0)
                {
                    var marker = new Ellipse
                    {
                        Width = 7,
                        Height = 7,
                        Fill = brush,
                        Stroke = Brushes.White,
                        StrokeThickness = 1
                    };
                    Canvas.SetLeft(marker, x - 3.5);
                    Canvas.SetTop(marker, y - 3.5);
                    ChartCanvas.Children.Add(marker);

                    // Add data label showing the value (quantity or revenue)
                    var labelText = isRevenueView ? CurrencyHelper.FormatCurrency(value) : value.ToString("0");
                    var dataLabel = new TextBlock
                    {
                        Text = labelText,
                        FontSize = 9,
                        Foreground = brush,
                        FontWeight = FontWeights.Bold,
                        Background = Brushes.White,
                        Padding = new Thickness(2, 1, 2, 1),
                        TextAlignment = TextAlignment.Center
                    };
                    var labelWidth = isRevenueView ? 50 : 30;
                    Canvas.SetLeft(dataLabel, x - labelWidth / 2);
                    Canvas.SetTop(dataLabel, y - 20);
                    ChartCanvas.Children.Add(dataLabel);
                }
            }

            ChartCanvas.Children.Add(polyline);

            // Legend entry - positioned at top in rows
            var legendRow = pIndex / legendItemsPerRow;
            var legendCol = pIndex % legendItemsPerRow;
            var legendItemX = legendX + legendCol * legendRowWidth;
            var legendItemY = legendY + legendRow * legendLineHeight;

            var legendMarker = new Rectangle
            {
                Width = 14,
                Height = 14,
                Fill = brush
            };
            Canvas.SetLeft(legendMarker, legendItemX);
            Canvas.SetTop(legendMarker, legendItemY);
            ChartCanvas.Children.Add(legendMarker);

            var legendText = new TextBlock
            {
                Text = productName,
                FontSize = 10,
                FontWeight = FontWeights.Medium
            };
            Canvas.SetLeft(legendText, legendItemX + 18);
            Canvas.SetTop(legendText, legendItemY - 1);
            ChartCanvas.Children.Add(legendText);
        }
    }

    private void ChartCanvas_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            DrawChart();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error drawing chart: {ex.Message}", "Error", 
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        // Allow window to close normally
    }
}


