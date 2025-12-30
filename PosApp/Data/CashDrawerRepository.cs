using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using PosApp.Models;

namespace PosApp.Data;

public static class CashDrawerRepository
{
    // Get current cash drawer balance
    public static decimal GetCurrentBalance()
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT COALESCE(SUM(
                CASE 
                    WHEN TransactionType = 'Sale' THEN Amount
                    WHEN TransactionType = 'Deposit' THEN Amount
                    WHEN TransactionType = 'Withdrawal' THEN -Amount
                    ELSE 0
                END
            ), 0) 
            FROM CashDrawerTransactions";

        var result = cmd.ExecuteScalar();
        return result == DBNull.Value ? 0 : Convert.ToDecimal(result);
    }

    // Record a sale transaction
    public static void RecordSale(decimal amount, string username)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO CashDrawerTransactions (TransactionType, Amount, Username, Date, Time, Notes)
            VALUES ($type, $amount, $username, $date, $time, $notes)";

        var now = DateTime.Now;
        cmd.Parameters.AddWithValue("$type", "Sale");
        cmd.Parameters.AddWithValue("$amount", amount);
        cmd.Parameters.AddWithValue("$username", username);
        cmd.Parameters.AddWithValue("$date", now.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$time", now.ToString("HH:mm:ss"));
        cmd.Parameters.AddWithValue("$notes", $"Sale transaction");

        cmd.ExecuteNonQuery();
    }

    // Record a deposit (add cash to drawer)
    public static void RecordDeposit(decimal amount, string username, string notes = "")
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO CashDrawerTransactions (TransactionType, Amount, Username, Date, Time, Notes)
            VALUES ($type, $amount, $username, $date, $time, $notes)";

        var now = DateTime.Now;
        cmd.Parameters.AddWithValue("$type", "Deposit");
        cmd.Parameters.AddWithValue("$amount", amount);
        cmd.Parameters.AddWithValue("$username", username);
        cmd.Parameters.AddWithValue("$date", now.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$time", now.ToString("HH:mm:ss"));
        cmd.Parameters.AddWithValue("$notes", string.IsNullOrWhiteSpace(notes) ? "Cash deposit" : notes);

        cmd.ExecuteNonQuery();
    }

    // Record a withdrawal and reset drawer
    public static void RecordWithdrawal(decimal amount, string username, string notes = "")
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO CashDrawerTransactions (TransactionType, Amount, Username, Date, Time, Notes)
            VALUES ($type, $amount, $username, $date, $time, $notes)";

        var now = DateTime.Now;
        cmd.Parameters.AddWithValue("$type", "Withdrawal");
        cmd.Parameters.AddWithValue("$amount", amount);
        cmd.Parameters.AddWithValue("$username", username);
        cmd.Parameters.AddWithValue("$date", now.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$time", now.ToString("HH:mm:ss"));
        cmd.Parameters.AddWithValue("$notes", string.IsNullOrWhiteSpace(notes) ? "Cash withdrawal" : notes);

        cmd.ExecuteNonQuery();
    }

    // Get all transactions (for history)
    public static IEnumerable<CashDrawerTransaction> GetAllTransactions()
    {
        var list = new List<CashDrawerTransaction>();
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, TransactionType, Amount, Username, Date, Time, Notes
            FROM CashDrawerTransactions
            ORDER BY Date DESC, Time DESC";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new CashDrawerTransaction
            {
                Id = reader.GetInt32(0),
                TransactionType = reader.GetString(1),
                Amount = reader.GetDecimal(2),
                Username = reader.GetString(3),
                Date = reader.GetString(4),
                Time = reader.GetString(5),
                Notes = reader.IsDBNull(6) ? string.Empty : reader.GetString(6)
            });
        }

        return list;
    }

    // Get transactions by date range
    public static IEnumerable<CashDrawerTransaction> GetTransactionsByDateRange(string startDate, string endDate)
    {
        var list = new List<CashDrawerTransaction>();
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, TransactionType, Amount, Username, Date, Time, Notes
            FROM CashDrawerTransactions
            WHERE Date >= $startDate AND Date <= $endDate
            ORDER BY Date DESC, Time DESC";

        cmd.Parameters.AddWithValue("$startDate", startDate);
        cmd.Parameters.AddWithValue("$endDate", endDate);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new CashDrawerTransaction
            {
                Id = reader.GetInt32(0),
                TransactionType = reader.GetString(1),
                Amount = reader.GetDecimal(2),
                Username = reader.GetString(3),
                Date = reader.GetString(4),
                Time = reader.GetString(5),
                Notes = reader.IsDBNull(6) ? string.Empty : reader.GetString(6)
            });
        }

        return list;
    }
}

