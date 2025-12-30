using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.IO;
using System.Text;
using Microsoft.Win32;
using PosApp.Data;
using PosApp.Models;
using PosApp.Helpers;
using OfficeOpenXml;

namespace PosApp.Views;

public partial class ReportsView : UserControl
{
    private ObservableCollection<Sale> _sales = new();

    public ReportsView()
    {
        InitializeComponent();
        FromDatePicker.SelectedDate = DateTime.Today.AddDays(-6);
        ToDatePicker.SelectedDate = DateTime.Today;
        RefreshDataAndChart();
    }

    private void DatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
    {
        RefreshDataAndChart();
    }

    private void RangeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        RefreshDataAndChart();
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshDataAndChart();
    }

    private void RefreshDataAndChart()
    {
        // During initial construction, controls might not be ready yet
        if (FromDatePicker == null || ToDatePicker == null || ChartCanvas == null)
        {
            return;
        }

        if (FromDatePicker.SelectedDate is not DateTime from ||
            ToDatePicker.SelectedDate is not DateTime to)
        {
            return;
        }

        var fromDate = from.Date;
        var toDateExclusive = to.Date.AddDays(1);

        // Grid: show all sales within the selected range
        _sales = new ObservableCollection<Sale>(
            SalesRepository.GetSalesBetween(fromDate, toDateExclusive));
        SalesDataGrid.ItemsSource = _sales;

        // Time trend chart: aggregate depending on selection
        var mode = (RangeComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Day";
        IEnumerable<(DateTime PeriodStart, decimal Total)> data;
        string labelFormat;

        if (mode == "Month")
        {
            data = SalesRepository.GetMonthlyTotals(fromDate, toDateExclusive);
            labelFormat = "MMM yy";
        }
        else
        {
            // Day or Week: show daily totals in the range
            data = SalesRepository.GetDailyTotals(fromDate, toDateExclusive);
            labelFormat = "MM-dd";
        }

        DrawTimeBars(data, labelFormat);
    }

    private void OpenProductChartButton_Click(object sender, RoutedEventArgs e)
    {
        if (FromDatePicker.SelectedDate is not DateTime from ||
            ToDatePicker.SelectedDate is not DateTime to)
        {
            MessageBox.Show("Please select valid date range.", "POS", 
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var fromDate = from.Date;
        var toDateExclusive = to.Date.AddDays(1);

        var chartWindow = new ProductChartWindow(fromDate, toDateExclusive);
        chartWindow.Show();
    }

    private void DrawTimeBars(IEnumerable<(DateTime PeriodStart, decimal Total)> data, string labelFormat)
    {
        ChartCanvas.Children.Clear();

        var points = data.ToList();
        if (points.Count == 0)
            return;

        var max = points.Max(p => p.Total);
        if (max <= 0) max = 1;

        var width = ChartCanvas.ActualWidth;
        var height = ChartCanvas.ActualHeight;
        if (width <= 0 || height <= 0)
        {
            // Delay drawing until layout pass is done
            ChartCanvas.Loaded -= ChartCanvasOnLoaded;
            ChartCanvas.Loaded += ChartCanvasOnLoaded;
            return;
        }

        // Use a consistent visual width so a single bar doesn't fill the whole chart
        var maxBarWidth = 40.0;
        var minBarWidth = 10.0;
        var gap = 10.0;

        var barWidth = Math.Min(maxBarWidth, Math.Max(minBarWidth, (width - gap * (points.Count + 1)) / points.Count));

        var totalBarsWidth = points.Count * barWidth + (points.Count + 1) * gap;
        var startOffset = Math.Max(0, (width - totalBarsWidth) / 2);

        for (int i = 0; i < points.Count; i++)
        {
            var (periodStart, total) = points[i];
            var x = startOffset + gap + i * (barWidth + gap);
            var barHeight = (double)total / (double)max * (height - 40); // leave some margins

            var rect = new Rectangle
            {
                Width = barWidth,
                Height = barHeight,
                Fill = new SolidColorBrush(Color.FromRgb(41, 98, 255))
            };

            var barTop = height - 30 - barHeight;

            Canvas.SetLeft(rect, x);
            Canvas.SetTop(rect, barTop);
            ChartCanvas.Children.Add(rect);

            // amount label inside the bar (or above if bar is too small)
            var amountLabel = new TextBlock
            {
                Text = CurrencyHelper.FormatCurrency(total),
                FontSize = 10,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Center,
                Width = barWidth
            };

            double amountY;
            if (barHeight >= 20)
            {
                // inside bar
                amountY = barTop + 2;
            }
            else
            {
                // bar too small – show just above
                amountY = barTop - 14;
                amountLabel.Foreground = Brushes.Black;
            }

            Canvas.SetLeft(amountLabel, x);
            Canvas.SetTop(amountLabel, amountY);
            ChartCanvas.Children.Add(amountLabel);

            // x-axis (date) label
            var label = new TextBlock
            {
                Text = periodStart.ToString(labelFormat),
                FontSize = 10
            };
            Canvas.SetLeft(label, x - barWidth / 2);
            Canvas.SetTop(label, height - 28);
            ChartCanvas.Children.Add(label);
        }

        // X-axis label
        var xAxisLabel = new TextBlock
        {
            Text = "Date",
            FontSize = 11,
            FontWeight = FontWeights.Bold
        };
        Canvas.SetLeft(xAxisLabel, width / 2 - 20);
        Canvas.SetTop(xAxisLabel, height - 14);
        ChartCanvas.Children.Add(xAxisLabel);

        // X-axis line
        var xAxisLine = new Line
        {
            X1 = 0,
            Y1 = height - 30,
            X2 = width,
            Y2 = height - 30,
            Stroke = Brushes.Gray,
            StrokeThickness = 1
        };
        ChartCanvas.Children.Add(xAxisLine);

        // Y-axis label
        var yAxisLabel = new TextBlock
        {
            Text = "Total Amount",
            FontSize = 11,
            FontWeight = FontWeights.Bold,
            RenderTransform = new RotateTransform(-90)
        };
        Canvas.SetLeft(yAxisLabel, 2);
        Canvas.SetTop(yAxisLabel, height / 2 + 20);
        ChartCanvas.Children.Add(yAxisLabel);


        // Legend
        var legendRect = new Rectangle
        {
            Width = 12,
            Height = 12,
            Fill = new SolidColorBrush(Color.FromRgb(41, 98, 255))
        };
        Canvas.SetLeft(legendRect, width - 120);
        Canvas.SetTop(legendRect, 8);
        ChartCanvas.Children.Add(legendRect);

        var legendText = new TextBlock
        {
            Text = "Total sales",
            FontSize = 11
        };
        Canvas.SetLeft(legendText, width - 102);
        Canvas.SetTop(legendText, 6);
        ChartCanvas.Children.Add(legendText);
    }

    private void ChartCanvasOnLoaded(object sender, RoutedEventArgs e)
    {
        RefreshDataAndChart();
    }

    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        if (_sales == null || _sales.Count == 0)
        {
            MessageBox.Show("There is no data to export.", "POS",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (FromDatePicker.SelectedDate is not DateTime from ||
            ToDatePicker.SelectedDate is not DateTime to)
        {
            MessageBox.Show("Please select valid date range.", "POS",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Export sales to Excel",
            Filter = "Excel Files (*.xlsx)|*.xlsx|Excel CSV (*.csv)|*.csv",
            FileName = $"sales_report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            var fromDate = from.Date;
            var toDateExclusive = to.Date.AddDays(1);

            // Check if user selected .xlsx or .csv
            if (dialog.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                // Export as CSV (original behavior)
                var sb = new StringBuilder();
                sb.AppendLine("Id,Date,Subtotal,Tax,Total");
                foreach (var sale in _sales)
                {
                    var line = string.Join(",",
                        sale.Id,
                        sale.Date.ToString("yyyy-MM-dd HH:mm:ss"),
                        CurrencyHelper.FormatCurrency(sale.Subtotal),
                        CurrencyHelper.FormatCurrency(sale.Tax),
                        CurrencyHelper.FormatCurrency(sale.Total));
                    sb.AppendLine(line);
                }

                File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
                MessageBox.Show("Export completed.\nYou can open the CSV file in Excel.", "POS",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                // Export as Excel with multiple sheets
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
                using var package = new ExcelPackage();

                // Sheet 1: Sales Summary
                var salesSheet = package.Workbook.Worksheets.Add("Sales Summary");
                salesSheet.Cells[1, 1].Value = "Sale ID";
                salesSheet.Cells[1, 2].Value = "Date";
                salesSheet.Cells[1, 3].Value = "Subtotal";
                salesSheet.Cells[1, 4].Value = "Tax";
                salesSheet.Cells[1, 5].Value = "Total";

                // Style header row
                using (var range = salesSheet.Cells[1, 1, 1, 5])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                }

                int row = 2;
                foreach (var sale in _sales)
                {
                    salesSheet.Cells[row, 1].Value = sale.Id;
                    salesSheet.Cells[row, 2].Value = sale.Date;
                    salesSheet.Cells[row, 2].Style.Numberformat.Format = "yyyy-mm-dd hh:mm:ss";
                    salesSheet.Cells[row, 3].Value = sale.Subtotal;
                    salesSheet.Cells[row, 3].Style.Numberformat.Format = "#,##0.00";
                    salesSheet.Cells[row, 4].Value = sale.Tax;
                    salesSheet.Cells[row, 4].Style.Numberformat.Format = "#,##0.00";
                    salesSheet.Cells[row, 5].Value = sale.Total;
                    salesSheet.Cells[row, 5].Style.Numberformat.Format = "#,##0.00";
                    row++;
                }

                // Auto-fit columns
                salesSheet.Cells[salesSheet.Dimension.Address].AutoFitColumns();

                // Sheet 2: Product Transactions
                var productsSheet = package.Workbook.Worksheets.Add("Product Transactions");
                productsSheet.Cells[1, 1].Value = "Sale ID";
                productsSheet.Cells[1, 2].Value = "Date";
                productsSheet.Cells[1, 3].Value = "Time";
                productsSheet.Cells[1, 4].Value = "Product Name";
                productsSheet.Cells[1, 5].Value = "Description";
                productsSheet.Cells[1, 6].Value = "Unit of Measure";
                productsSheet.Cells[1, 7].Value = "Unit Price";
                productsSheet.Cells[1, 8].Value = "Quantity";
                productsSheet.Cells[1, 9].Value = "Line Total";
                productsSheet.Cells[1, 10].Value = "Sold By";

                // Style header row
                using (var range = productsSheet.Cells[1, 1, 1, 10])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                }

                // Get product transactions with user info
                var productTransactions = SalesRepository.GetProductTransactionsWithUser(fromDate, toDateExclusive);
                row = 2;
                foreach (var transaction in productTransactions)
                {
                    productsSheet.Cells[row, 1].Value = transaction.SaleId;
                    productsSheet.Cells[row, 2].Value = transaction.SaleDate.Date;
                    productsSheet.Cells[row, 2].Style.Numberformat.Format = "yyyy-mm-dd";
                    productsSheet.Cells[row, 3].Value = transaction.SaleDate;
                    productsSheet.Cells[row, 3].Style.Numberformat.Format = "hh:mm:ss";
                    productsSheet.Cells[row, 4].Value = transaction.ProductName;
                    productsSheet.Cells[row, 5].Value = transaction.Description;
                    productsSheet.Cells[row, 6].Value = transaction.UnitOfMeasure;
                    productsSheet.Cells[row, 7].Value = transaction.UnitPrice;
                    productsSheet.Cells[row, 7].Style.Numberformat.Format = "#,##0.00";
                    productsSheet.Cells[row, 8].Value = transaction.Quantity;
                    productsSheet.Cells[row, 9].Value = transaction.LineTotal;
                    productsSheet.Cells[row, 9].Style.Numberformat.Format = "#,##0.00";
                    productsSheet.Cells[row, 10].Value = transaction.Username;
                    row++;
                }

                // Auto-fit columns
                productsSheet.Cells[productsSheet.Dimension.Address].AutoFitColumns();

                // Save the file
                var fileInfo = new FileInfo(dialog.FileName);
                package.SaveAs(fileInfo);

                MessageBox.Show($"Export completed successfully!\n\n" +
                    $"Sheet 1: Sales Summary ({_sales.Count} sales)\n" +
                    $"Sheet 2: Product Transactions ({productTransactions.Count()} items)\n\n" +
                    $"File saved to:\n{dialog.FileName}", "POS",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error exporting data:\n{ex.Message}\n\n{ex.StackTrace}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExportProductsByDateButton_Click(object sender, RoutedEventArgs e)
    {
        if (FromDatePicker.SelectedDate is not DateTime fromDate ||
            ToDatePicker.SelectedDate is not DateTime toDate)
        {
            MessageBox.Show("Please select both From and To dates.", "POS",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (fromDate > toDate)
        {
            MessageBox.Show("From date must be before or equal to To date.", "POS",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Export Product Transactions by Date Range",
            Filter = "Excel Files (*.xlsx)|*.xlsx",
            FileName = $"product_transactions_{fromDate:yyyyMMdd}_to_{toDate:yyyyMMdd}.xlsx"
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            var from = fromDate.Date;
            var toExclusive = toDate.Date.AddDays(1); // Make it exclusive for the query

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage();

            // Create Product Transactions sheet
            var productsSheet = package.Workbook.Worksheets.Add("Product Transactions");
            productsSheet.Cells[1, 1].Value = "Transaction Date";
            productsSheet.Cells[1, 2].Value = "Transaction Time";
            productsSheet.Cells[1, 3].Value = "Sale ID";
            productsSheet.Cells[1, 4].Value = "Product Name";
            productsSheet.Cells[1, 5].Value = "Description";
            productsSheet.Cells[1, 6].Value = "Unit of Measure";
            productsSheet.Cells[1, 7].Value = "Unit Price";
            productsSheet.Cells[1, 8].Value = "Quantity";
            productsSheet.Cells[1, 9].Value = "Line Total";
            productsSheet.Cells[1, 10].Value = "Sold By";

            // Style header row
            using (var range = productsSheet.Cells[1, 1, 1, 10])
            {
                range.Style.Font.Bold = true;
                range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
            }

            // Get product transactions for the selected date range
            var productTransactions = SalesRepository.GetProductTransactionsWithUser(from, toExclusive).ToList();
            int productRow = 2;
            int totalProducts = productTransactions.Count;

            foreach (var product in productTransactions)
            {
                productsSheet.Cells[productRow, 1].Value = product.SaleDate.ToLocalTime().ToString("yyyy-MM-dd");
                productsSheet.Cells[productRow, 2].Value = product.SaleDate.ToLocalTime().ToString("HH:mm:ss");
                productsSheet.Cells[productRow, 3].Value = product.SaleId;
                productsSheet.Cells[productRow, 4].Value = product.ProductName;
                productsSheet.Cells[productRow, 5].Value = product.Description;
                productsSheet.Cells[productRow, 6].Value = product.UnitOfMeasure;
                productsSheet.Cells[productRow, 7].Value = product.UnitPrice;
                productsSheet.Cells[productRow, 7].Style.Numberformat.Format = "#,##0.00";
                productsSheet.Cells[productRow, 8].Value = product.Quantity;
                productsSheet.Cells[productRow, 9].Value = product.LineTotal;
                productsSheet.Cells[productRow, 9].Style.Numberformat.Format = "#,##0.00";
                productsSheet.Cells[productRow, 10].Value = product.Username;
                productRow++;
            }

            // Auto-fit columns
            productsSheet.Cells[productsSheet.Dimension.Address].AutoFitColumns();

            // Save the file
            var fileInfo = new FileInfo(dialog.FileName);
            package.SaveAs(fileInfo);

            MessageBox.Show($"Export completed successfully!\n\n" +
                $"Date Range: {fromDate:yyyy-MM-dd} to {toDate:yyyy-MM-dd}\n" +
                $"Product Transactions: {totalProducts} items\n\n" +
                $"File saved to:\n{dialog.FileName}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error exporting product transactions:\n{ex.Message}\n\n{ex.StackTrace}", "POS",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

}
