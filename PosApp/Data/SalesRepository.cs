using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;
using PosApp.Models;

namespace PosApp.Data;

public static class SalesRepository
{
    public static void CreateSale(List<CartItem> cartItems, string username = "")
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var tx = connection.BeginTransaction();

        try
        {
            var subtotal = cartItems.Sum(c => c.LineTotal);
            var tax = 0m;
            var total = subtotal;

            long saleId;

            using (var cmd = connection.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText =
                    "INSERT INTO Sales (Date, Subtotal, Tax, Total, Username) VALUES ($d, $s, $t, $tot, $u); " +
                    "SELECT last_insert_rowid();";
                cmd.Parameters.AddWithValue("$d", DateTime.UtcNow.ToString("o"));
                cmd.Parameters.AddWithValue("$s", subtotal);
                cmd.Parameters.AddWithValue("$t", tax);
                cmd.Parameters.AddWithValue("$tot", total);
                cmd.Parameters.AddWithValue("$u", string.IsNullOrWhiteSpace(username) ? "Unknown" : username);
                saleId = (long)cmd.ExecuteScalar()!;
            }

            foreach (var item in cartItems)
            {
                using var cmdItem = connection.CreateCommand();
                cmdItem.Transaction = tx;
                cmdItem.CommandText =
                    @"INSERT INTO SaleItems 
                        (SaleId, ProductId, ProductName, Description, UnitOfMeasure, UnitPrice, Quantity, LineTotal)
                      VALUES ($sid, $pid, $pname, $desc, $um, $price, $qty, $total)";
                cmdItem.Parameters.AddWithValue("$sid", saleId);
                cmdItem.Parameters.AddWithValue("$pid", item.ProductId);
                cmdItem.Parameters.AddWithValue("$pname", item.ProductName);
                cmdItem.Parameters.AddWithValue("$desc", item.Description);
                cmdItem.Parameters.AddWithValue("$um", item.UnitOfMeasure);
                cmdItem.Parameters.AddWithValue("$price", item.UnitPrice);
                cmdItem.Parameters.AddWithValue("$qty", item.Quantity);
                cmdItem.Parameters.AddWithValue("$total", item.LineTotal);
                cmdItem.ExecuteNonQuery();

                // Decrease stock
                using var cmdStock = connection.CreateCommand();
                cmdStock.Transaction = tx;
                cmdStock.CommandText =
                    "UPDATE Products SET Stock = Stock - $qty WHERE Id = $pid";
                cmdStock.Parameters.AddWithValue("$qty", item.Quantity);
                cmdStock.Parameters.AddWithValue("$pid", item.ProductId);
                cmdStock.ExecuteNonQuery();
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public static IEnumerable<Sale> GetSalesForDate(DateTime date)
    {
        var list = new List<Sale>();
        using var connection = Database.GetConnection();
        connection.Open();

        var start = date.Date;
        var end = start.AddDays(1);

        using var cmd = connection.CreateCommand();
        cmd.CommandText =
            "SELECT Id, Date, Subtotal, Tax, Total FROM Sales WHERE Date >= $s AND Date < $e ORDER BY Date";
        cmd.Parameters.AddWithValue("$s", start.ToString("o"));
        cmd.Parameters.AddWithValue("$e", end.ToString("o"));

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Sale
            {
                Id = reader.GetInt32(0),
                Date = DateTime.Parse(reader.GetString(1)),
                Subtotal = reader.GetDecimal(2),
                Tax = reader.GetDecimal(3),
                Total = reader.GetDecimal(4)
            });
        }

        return list;
    }

    public static IEnumerable<Sale> GetSalesBetween(DateTime from, DateTime to)
    {
        var list = new List<Sale>();
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText =
            "SELECT Id, Date, Subtotal, Tax, Total FROM Sales WHERE Date >= $s AND Date < $e ORDER BY Date";
        cmd.Parameters.AddWithValue("$s", from.ToString("o"));
        cmd.Parameters.AddWithValue("$e", to.ToString("o"));

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Sale
            {
                Id = reader.GetInt32(0),
                Date = DateTime.Parse(reader.GetString(1)),
                Subtotal = reader.GetDecimal(2),
                Tax = reader.GetDecimal(3),
                Total = reader.GetDecimal(4)
            });
        }

        return list;
    }

    public static IEnumerable<(DateTime PeriodStart, decimal Total)> GetDailyTotals(DateTime from, DateTime to)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText =
            @"SELECT substr(Date, 1, 10) as Day, SUM(Total)
              FROM Sales
              WHERE Date >= $from AND Date < $to
              GROUP BY Day
              ORDER BY Day";
        cmd.Parameters.AddWithValue("$from", from.ToString("o"));
        cmd.Parameters.AddWithValue("$to", to.ToString("o"));

        using var reader = cmd.ExecuteReader();
        var result = new List<(DateTime, decimal)>();
        while (reader.Read())
        {
            var dayString = reader.GetString(0);
            var day = DateTime.Parse(dayString);
            var total = reader.GetDecimal(1);
            result.Add((day, total));
        }

        return result;
    }

    public static IEnumerable<(DateTime PeriodStart, decimal Total)> GetMonthlyTotals(DateTime from, DateTime to)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText =
            @"SELECT substr(Date, 1, 7) as Month, SUM(Total)
              FROM Sales
              WHERE Date >= $from AND Date < $to
              GROUP BY Month
              ORDER BY Month";
        cmd.Parameters.AddWithValue("$from", from.ToString("o"));
        cmd.Parameters.AddWithValue("$to", to.ToString("o"));

        using var reader = cmd.ExecuteReader();
        var result = new List<(DateTime, decimal)>();
        while (reader.Read())
        {
            var monthString = reader.GetString(0) + "-01";
            var month = DateTime.Parse(monthString);
            var total = reader.GetDecimal(1);
            result.Add((month, total));
        }

        return result;
    }

    public static IEnumerable<(string ProductName, decimal Quantity)> GetProductTotals(DateTime from, DateTime to)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText =
            @"SELECT ProductName, SUM(Quantity) AS Qty
              FROM SaleItems
              WHERE SaleId IN (
                  SELECT Id FROM Sales WHERE Date >= $from AND Date < $to
              )
              GROUP BY ProductName
              ORDER BY Qty DESC";
        cmd.Parameters.AddWithValue("$from", from.ToString("o"));
        cmd.Parameters.AddWithValue("$to", to.ToString("o"));

        using var reader = cmd.ExecuteReader();
        var result = new List<(string, decimal)>();
        while (reader.Read())
        {
            var name = reader.GetString(0);
            var qty = reader.GetDecimal(1);
            result.Add((name, qty));
        }

        return result;
    }

    public static IEnumerable<(string ProductName, DateTime Date, decimal Quantity)> GetProductDailyTotals(DateTime from, DateTime to)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText =
            @"SELECT si.ProductName,
                     substr(s.Date, 1, 10) as Day,
                     SUM(si.Quantity) AS Qty
              FROM SaleItems si
              INNER JOIN Sales s ON s.Id = si.SaleId
              WHERE s.Date >= $from AND s.Date < $to
              GROUP BY si.ProductName, Day
              ORDER BY Day, si.ProductName";
        cmd.Parameters.AddWithValue("$from", from.ToString("o"));
        cmd.Parameters.AddWithValue("$to", to.ToString("o"));

        using var reader = cmd.ExecuteReader();
        var result = new List<(string, DateTime, decimal)>();
        while (reader.Read())
        {
            var name = reader.GetString(0);
            var dayString = reader.GetString(1);
            var day = DateTime.Parse(dayString);
            var qty = reader.GetDecimal(2);
            result.Add((name, day, qty));
        }

        return result;
    }

    public static IEnumerable<(string ProductName, DateTime Date, decimal Revenue)> GetProductDailyRevenue(DateTime from, DateTime to)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText =
            @"SELECT si.ProductName,
                     substr(s.Date, 1, 10) as Day,
                     SUM(si.LineTotal) AS Revenue
              FROM SaleItems si
              INNER JOIN Sales s ON s.Id = si.SaleId
              WHERE s.Date >= $from AND s.Date < $to
              GROUP BY si.ProductName, Day
              ORDER BY Day, si.ProductName";
        cmd.Parameters.AddWithValue("$from", from.ToString("o"));
        cmd.Parameters.AddWithValue("$to", to.ToString("o"));

        using var reader = cmd.ExecuteReader();
        var result = new List<(string, DateTime, decimal)>();
        while (reader.Read())
        {
            var name = reader.GetString(0);
            var dayString = reader.GetString(1);
            var day = DateTime.Parse(dayString);
            var revenue = reader.GetDecimal(2);
            result.Add((name, day, revenue));
        }

        return result;
    }

    // Get sale items by sale ID
    public static IEnumerable<SaleItem> GetSaleItemsBySaleId(int saleId)
    {
        var list = new List<SaleItem>();
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, SaleId, ProductId, ProductName, Description, UnitOfMeasure, UnitPrice, Quantity, LineTotal
            FROM SaleItems
            WHERE SaleId = $saleId
            ORDER BY Id";

        cmd.Parameters.AddWithValue("$saleId", saleId);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new SaleItem
            {
                Id = reader.GetInt32(0),
                SaleId = reader.GetInt32(1),
                ProductId = reader.GetInt32(2),
                ProductName = reader.GetString(3),
                Description = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                UnitOfMeasure = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                UnitPrice = reader.GetDecimal(6),
                Quantity = reader.GetInt32(7),
                LineTotal = reader.GetDecimal(8)
            });
        }

        return list;
    }

    // Find a Sale that matches a CashDrawerTransaction by date/time and amount
    // This matches Sales (UTC) with CashDrawerTransactions (local time)
    public static int? FindSaleIdForTransaction(string transactionDate, string transactionTime, decimal amount)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        // Parse the transaction date and time (local time)
        if (!DateTime.TryParse($"{transactionDate} {transactionTime}", out var transactionDateTime))
        {
            return null;
        }

        // Convert to UTC for comparison (Sales are stored in UTC)
        var transactionDateTimeUtc = transactionDateTime.ToUniversalTime();
        
        // Use a wider time window to account for potential timing differences
        // Sales are created first, then cash drawer transaction is recorded
        var startRange = transactionDateTimeUtc.AddMinutes(-5); // Allow 5 minutes before
        var endRange = transactionDateTimeUtc.AddMinutes(5);     // Allow 5 minutes after

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT Id
            FROM Sales
            WHERE Date >= $startDate AND Date <= $endDate
            AND ABS(Total - $amount) < 0.01
            ORDER BY ABS(julianday(Date) - julianday($targetDate))
            LIMIT 1";

        cmd.Parameters.AddWithValue("$startDate", startRange.ToString("o"));
        cmd.Parameters.AddWithValue("$endDate", endRange.ToString("o"));
        cmd.Parameters.AddWithValue("$amount", amount);
        cmd.Parameters.AddWithValue("$targetDate", transactionDateTimeUtc.ToString("o"));

        var result = cmd.ExecuteScalar();
        return result == null || result == DBNull.Value ? null : Convert.ToInt32(result);
    }

    // Get all product transactions with sale date and username for a date range
    public static IEnumerable<(int SaleId, DateTime SaleDate, string ProductName, string Description, string UnitOfMeasure, decimal UnitPrice, int Quantity, decimal LineTotal, string Username)> GetProductTransactionsWithUser(DateTime from, DateTime to)
    {
        var list = new List<(int, DateTime, string, string, string, decimal, int, decimal, string)>();
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT 
                s.Id AS SaleId,
                s.Date AS SaleDate,
                si.ProductName,
                COALESCE(si.Description, '') AS Description,
                COALESCE(si.UnitOfMeasure, '') AS UnitOfMeasure,
                si.UnitPrice,
                si.Quantity,
                si.LineTotal,
                COALESCE(s.Username, 'Unknown') AS Username
            FROM SaleItems si
            INNER JOIN Sales s ON s.Id = si.SaleId
            WHERE s.Date >= $from AND s.Date < $to
            ORDER BY s.Date DESC, si.ProductName";

        cmd.Parameters.AddWithValue("$from", from.ToString("o"));
        cmd.Parameters.AddWithValue("$to", to.ToString("o"));

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var saleId = reader.GetInt32(0);
            var saleDate = DateTime.Parse(reader.GetString(1));
            var productName = reader.GetString(2);
            var description = reader.IsDBNull(3) ? string.Empty : reader.GetString(3);
            var unitOfMeasure = reader.IsDBNull(4) ? string.Empty : reader.GetString(4);
            var unitPrice = reader.GetDecimal(5);
            var quantity = reader.GetInt32(6);
            var lineTotal = reader.GetDecimal(7);
            var username = reader.IsDBNull(8) ? "Unknown" : reader.GetString(8);

            list.Add((saleId, saleDate, productName, description, unitOfMeasure, unitPrice, quantity, lineTotal, username));
        }

        return list;
    }

    // Get all product transactions with transaction date/time and username (for export)
    public static IEnumerable<(int SaleId, string TransactionDate, string TransactionTime, string ProductName, string Description, string UnitOfMeasure, decimal UnitPrice, int Quantity, decimal LineTotal, string Username)> GetAllProductTransactionsWithTransactionInfo()
    {
        var list = new List<(int, string, string, string, string, string, decimal, int, decimal, string)>();
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT 
                s.Id AS SaleId,
                substr(s.Date, 1, 10) AS TransactionDate,
                substr(s.Date, 12, 8) AS TransactionTime,
                si.ProductName,
                COALESCE(si.Description, '') AS Description,
                COALESCE(si.UnitOfMeasure, '') AS UnitOfMeasure,
                si.UnitPrice,
                si.Quantity,
                si.LineTotal,
                COALESCE(s.Username, 'Unknown') AS Username
            FROM SaleItems si
            INNER JOIN Sales s ON s.Id = si.SaleId
            ORDER BY s.Date DESC, si.ProductName";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var saleId = reader.GetInt32(0);
            var transactionDate = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
            var transactionTime = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
            var productName = reader.GetString(3);
            var description = reader.IsDBNull(4) ? string.Empty : reader.GetString(4);
            var unitOfMeasure = reader.IsDBNull(5) ? string.Empty : reader.GetString(5);
            var unitPrice = reader.GetDecimal(6);
            var quantity = reader.GetInt32(7);
            var lineTotal = reader.GetDecimal(8);
            var username = reader.IsDBNull(9) ? "Unknown" : reader.GetString(9);

            list.Add((saleId, transactionDate, transactionTime, productName, description, unitOfMeasure, unitPrice, quantity, lineTotal, username));
        }

        return list;
    }

    // Get daily sales trends for a specific product
    public static IEnumerable<(DateTime Date, decimal Quantity, decimal Revenue, int SaleCount)> GetProductDailyTrends(string productName, DateTime from, DateTime to)
    {
        var list = new List<(DateTime, decimal, decimal, int)>();
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT 
                substr(s.Date, 1, 10) as Day,
                SUM(si.Quantity) AS TotalQuantity,
                SUM(si.LineTotal) AS TotalRevenue,
                COUNT(DISTINCT s.Id) AS SaleCount
            FROM SaleItems si
            INNER JOIN Sales s ON s.Id = si.SaleId
            WHERE si.ProductName = $productName 
                AND s.Date >= $from AND s.Date < $to
            GROUP BY Day
            ORDER BY Day";
        cmd.Parameters.AddWithValue("$productName", productName);
        cmd.Parameters.AddWithValue("$from", from.ToString("o"));
        cmd.Parameters.AddWithValue("$to", to.ToString("o"));

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var dayString = reader.GetString(0);
            var day = DateTime.Parse(dayString);
            var quantity = reader.GetDecimal(1);
            var revenue = reader.GetDecimal(2);
            var saleCount = reader.GetInt32(3);
            list.Add((day, quantity, revenue, saleCount));
        }

        return list;
    }

    // Get monthly sales trends for a specific product
    public static IEnumerable<(DateTime Month, decimal Quantity, decimal Revenue, int SaleCount)> GetProductMonthlyTrends(string productName, DateTime from, DateTime to)
    {
        var list = new List<(DateTime, decimal, decimal, int)>();
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT 
                substr(s.Date, 1, 7) as Month,
                SUM(si.Quantity) AS TotalQuantity,
                SUM(si.LineTotal) AS TotalRevenue,
                COUNT(DISTINCT s.Id) AS SaleCount
            FROM SaleItems si
            INNER JOIN Sales s ON s.Id = si.SaleId
            WHERE si.ProductName = $productName 
                AND s.Date >= $from AND s.Date < $to
            GROUP BY Month
            ORDER BY Month";
        cmd.Parameters.AddWithValue("$productName", productName);
        cmd.Parameters.AddWithValue("$from", from.ToString("o"));
        cmd.Parameters.AddWithValue("$to", to.ToString("o"));

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var monthString = reader.GetString(0) + "-01";
            var month = DateTime.Parse(monthString);
            var quantity = reader.GetDecimal(1);
            var revenue = reader.GetDecimal(2);
            var saleCount = reader.GetInt32(3);
            list.Add((month, quantity, revenue, saleCount));
        }

        return list;
    }

    // Get overall totals for a specific product in a date range
    public static (decimal TotalQuantity, decimal TotalRevenue, int TotalSaleCount) GetProductOverallTotals(string productName, DateTime from, DateTime to)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT 
                SUM(si.Quantity) AS TotalQuantity,
                SUM(si.LineTotal) AS TotalRevenue,
                COUNT(DISTINCT s.Id) AS TotalSaleCount
            FROM SaleItems si
            INNER JOIN Sales s ON s.Id = si.SaleId
            WHERE si.ProductName = $productName 
                AND s.Date >= $from AND s.Date < $to";
        cmd.Parameters.AddWithValue("$productName", productName);
        cmd.Parameters.AddWithValue("$from", from.ToString("o"));
        cmd.Parameters.AddWithValue("$to", to.ToString("o"));

        using var reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            var totalQuantity = reader.IsDBNull(0) ? 0m : reader.GetDecimal(0);
            var totalRevenue = reader.IsDBNull(1) ? 0m : reader.GetDecimal(1);
            var totalSaleCount = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
            return (totalQuantity, totalRevenue, totalSaleCount);
        }

        return (0m, 0m, 0);
    }
}
