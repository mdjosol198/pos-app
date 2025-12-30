using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PosApp.Data;
using PosApp.Helpers;

namespace PosApp.Views;

public partial class ProductSalesTrendWindow : Window
{
    private string _productName;
    private bool _isInitialized = false;

    public ProductSalesTrendWindow(string productName)
    {
        _productName = productName;
        InitializeComponent();
        
        ProductNameTextBlock.Text = $"Sales Trends: {productName}";
        
        // Set default date range (last 30 days)
        ToDatePicker.SelectedDate = DateTime.Today;
        FromDatePicker.SelectedDate = DateTime.Today.AddDays(-30);
        
        // Wait for window to be fully loaded and sized before drawing
        Loaded += (_, _) =>
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    _isInitialized = true;
                    RefreshData();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error loading trends: {ex.Message}", "Error", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        };
    }

    private void PeriodComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized)
            return;
        RefreshData();
    }

    private void DatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized)
            return;
        RefreshData();
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshData();
    }

    private void RefreshData()
    {
        if (FromDatePicker.SelectedDate is not DateTime fromDate ||
            ToDatePicker.SelectedDate is not DateTime toDate)
        {
            return;
        }

        if (fromDate > toDate)
        {
            MessageBox.Show("From date must be before or equal to To date.", "POS",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var from = fromDate.Date;
        var toExclusive = toDate.Date.AddDays(1);

        try
        {
            var isMonthly = (PeriodComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() == "Per Month";

            // Get overall totals
            var (totalQuantity, totalRevenue, totalSaleCount) = 
                SalesRepository.GetProductOverallTotals(_productName, from, toExclusive);

            // Update summary
            TotalQuantityTextBlock.Text = totalQuantity.ToString("N0");
            TotalRevenueTextBlock.Text = CurrencyHelper.FormatCurrency(totalRevenue);
            TotalSalesTextBlock.Text = totalSaleCount.ToString("N0");

            // Get trend data
            IEnumerable<(DateTime Period, decimal Quantity, decimal Revenue, int SaleCount)> trendData;
            string labelFormat;

            if (isMonthly)
            {
                var monthlyData = SalesRepository.GetProductMonthlyTrends(_productName, from, toExclusive);
                trendData = monthlyData.Select(m => (m.Month, m.Quantity, m.Revenue, m.SaleCount));
                labelFormat = "MMM yyyy";
            }
            else
            {
                var dailyData = SalesRepository.GetProductDailyTrends(_productName, from, toExclusive);
                trendData = dailyData.Select(d => (d.Date, d.Quantity, d.Revenue, d.SaleCount));
                labelFormat = "MM-dd";
            }

            var trendsList = trendData.ToList();

            // Update DataGrid
            var gridItems = trendsList.Select(t => new
            {
                Period = t.Period.ToString(labelFormat),
                Quantity = t.Quantity,
                Revenue = t.Revenue,
                SaleCount = t.SaleCount
            }).ToList();

            TrendsDataGrid.ItemsSource = gridItems;

            // Draw chart
            DrawChart(trendsList, labelFormat);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading trends: {ex.Message}\n\n{ex.StackTrace}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void DrawChart(List<(DateTime Period, decimal Quantity, decimal Revenue, int SaleCount)> data, string labelFormat)
    {
        ChartCanvas.Children.Clear();

        if (data.Count == 0)
        {
            var noDataText = new TextBlock
            {
                Text = "No sales data available for the selected date range.",
                FontSize = 14,
                Foreground = Brushes.Gray
            };
            Canvas.SetLeft(noDataText, 100);
            Canvas.SetTop(noDataText, 100);
            ChartCanvas.Children.Add(noDataText);
            return;
        }

        var maxRevenue = data.Max(d => d.Revenue);
        if (maxRevenue <= 0) maxRevenue = 1;

        var width = ChartCanvas.ActualWidth;
        var height = ChartCanvas.ActualHeight;
        if (width <= 0 || height <= 0)
        {
            ChartCanvas.Loaded -= ChartCanvas_Loaded;
            ChartCanvas.Loaded += ChartCanvas_Loaded;
            return;
        }

        // Use a consistent visual width
        var maxBarWidth = 40.0;
        var minBarWidth = 10.0;
        var gap = 10.0;

        var barWidth = Math.Min(maxBarWidth, Math.Max(minBarWidth, (width - gap * (data.Count + 1)) / data.Count));
        var totalBarsWidth = data.Count * barWidth + (data.Count + 1) * gap;
        var startOffset = Math.Max(0, (width - totalBarsWidth) / 2);

        // Draw bars
        for (int i = 0; i < data.Count; i++)
        {
            var (period, quantity, revenue, saleCount) = data[i];
            var x = startOffset + gap + i * (barWidth + gap);
            var barHeight = (double)revenue / (double)maxRevenue * (height - 60); // leave margins

            var rect = new Rectangle
            {
                Width = barWidth,
                Height = barHeight,
                Fill = new SolidColorBrush(Color.FromRgb(41, 98, 255))
            };

            var barTop = height - 50 - barHeight;

            Canvas.SetLeft(rect, x);
            Canvas.SetTop(rect, barTop);
            ChartCanvas.Children.Add(rect);

            // Revenue label inside or above bar
            var revenueLabel = new TextBlock
            {
                Text = CurrencyHelper.FormatCurrency(revenue),
                FontSize = 9,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Center,
                Width = barWidth
            };

            double revenueY;
            if (barHeight >= 20)
            {
                revenueY = barTop + 2;
            }
            else
            {
                revenueY = barTop - 14;
                revenueLabel.Foreground = Brushes.Black;
            }

            Canvas.SetLeft(revenueLabel, x);
            Canvas.SetTop(revenueLabel, revenueY);
            ChartCanvas.Children.Add(revenueLabel);

            // Period label (x-axis)
            var periodLabel = new TextBlock
            {
                Text = period.ToString(labelFormat),
                FontSize = 9
            };
            Canvas.SetLeft(periodLabel, x - barWidth / 2);
            Canvas.SetTop(periodLabel, height - 48);
            ChartCanvas.Children.Add(periodLabel);
        }

        // Y-axis label
        var yAxisLabel = new TextBlock
        {
            Text = "Revenue (₱)",
            FontSize = 11,
            FontWeight = FontWeights.Bold
        };
        Canvas.SetLeft(yAxisLabel, 10);
        Canvas.SetTop(yAxisLabel, 10);
        ChartCanvas.Children.Add(yAxisLabel);

        // X-axis label
        var isMonthly = labelFormat.Contains("yyyy");
        var xAxisLabel = new TextBlock
        {
            Text = isMonthly ? "Month" : "Date",
            FontSize = 11,
            FontWeight = FontWeights.Bold
        };
        Canvas.SetLeft(xAxisLabel, width / 2 - 20);
        Canvas.SetTop(xAxisLabel, height - 20);
        ChartCanvas.Children.Add(xAxisLabel);
    }

    private void ChartCanvas_Loaded(object sender, RoutedEventArgs e)
    {
        if (FromDatePicker.SelectedDate is not DateTime fromDate ||
            ToDatePicker.SelectedDate is not DateTime toDate)
        {
            return;
        }

        var from = fromDate.Date;
        var toExclusive = toDate.Date.AddDays(1);
        var isMonthly = (PeriodComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() == "Per Month";

        try
        {
            IEnumerable<(DateTime Period, decimal Quantity, decimal Revenue, int SaleCount)> trendData;
            string labelFormat;

            if (isMonthly)
            {
                var monthlyData = SalesRepository.GetProductMonthlyTrends(_productName, from, toExclusive);
                trendData = monthlyData.Select(m => (m.Month, m.Quantity, m.Revenue, m.SaleCount));
                labelFormat = "MMM yyyy";
            }
            else
            {
                var dailyData = SalesRepository.GetProductDailyTrends(_productName, from, toExclusive);
                trendData = dailyData.Select(d => (d.Date, d.Quantity, d.Revenue, d.SaleCount));
                labelFormat = "MM-dd";
            }

            DrawChart(trendData.ToList(), labelFormat);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error drawing chart: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        // Clean up if needed
    }
}

