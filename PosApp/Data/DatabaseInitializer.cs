using System;
using Microsoft.Data.Sqlite;
using PosApp.Helpers;
using PosApp.Models;

namespace PosApp.Data;

public static class DatabaseInitializer
{
    public static void Initialize()
    {
        try
        {
            Logger.Log("DatabaseInitializer: Getting database connection...");
            using var connection = Database.GetConnection();
            Logger.Log("DatabaseInitializer: Opening database connection...");
            connection.Open();
            Logger.Log("DatabaseInitializer: Database connection opened successfully");

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,
    Role TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Products (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Barcode TEXT,
    Description TEXT,
    UnitOfMeasure TEXT,
    Price REAL NOT NULL,
    Stock INTEGER NOT NULL
);

CREATE TABLE IF NOT EXISTS Sales (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Date TEXT NOT NULL,
    Subtotal REAL NOT NULL,
    Tax REAL NOT NULL,
    Total REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS SaleItems (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    SaleId INTEGER NOT NULL,
    ProductId INTEGER NOT NULL,
    ProductName TEXT NOT NULL,
    UnitPrice REAL NOT NULL,
    Quantity INTEGER NOT NULL,
    LineTotal REAL NOT NULL,
    FOREIGN KEY (SaleId) REFERENCES Sales(Id)
);

CREATE TABLE IF NOT EXISTS CashDrawerTransactions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TransactionType TEXT NOT NULL,
    Amount REAL NOT NULL,
    Username TEXT NOT NULL,
    Date TEXT NOT NULL,
    Time TEXT NOT NULL,
    Notes TEXT
);
";
            cmd.ExecuteNonQuery();
        }

        // Ensure additional columns exist on existing databases (Barcode, Description, UnitOfMeasure)
        EnsureColumnExists(connection, "Products", "Barcode", "TEXT");
        EnsureColumnExists(connection, "Products", "Description", "TEXT");
        EnsureColumnExists(connection, "Products", "UnitOfMeasure", "TEXT");

        // Ensure extra info on sale items (Description, UnitOfMeasure)
        EnsureColumnExists(connection, "SaleItems", "Description", "TEXT");
        EnsureColumnExists(connection, "SaleItems", "UnitOfMeasure", "TEXT");
        
        // Ensure Username column exists in Sales table
        EnsureColumnExists(connection, "Sales", "Username", "TEXT");

        // Seed default admin user and some products if empty
        using (var checkCmd = connection.CreateCommand())
        {
            checkCmd.CommandText = "SELECT COUNT(*) FROM Users";
            var count = Convert.ToInt32(checkCmd.ExecuteScalar());
            if (count == 0)
            {
                using var insertCmd = connection.CreateCommand();
                insertCmd.CommandText =
                    "INSERT INTO Users (Username, PasswordHash, Role) VALUES ($u, $p, $r)";
                insertCmd.Parameters.AddWithValue("$u", "admin");
                insertCmd.Parameters.AddWithValue("$p", HashPassword("admin"));
                insertCmd.Parameters.AddWithValue("$r", "Admin");
                insertCmd.ExecuteNonQuery();
            }
        }

        using (var checkProd = connection.CreateCommand())
        {
            checkProd.CommandText = "SELECT COUNT(*) FROM Products";
            var count = Convert.ToInt32(checkProd.ExecuteScalar());
            if (count == 0)
            {
                using var insertProd = connection.CreateCommand();
                insertProd.CommandText =
                    "INSERT INTO Products (Name, Barcode, Description, UnitOfMeasure, Price, Stock) VALUES " +
                    "('Sample Item 1', '10001', 'Sample description 1', 'pcs', 10.00, 100)," +
                    "('Sample Item 2', '10002', 'Sample description 2', 'box', 25.50, 50)," +
                    "('Sample Item 3', '10003', 'Sample description 3', 'pcs', 5.75, 200);";
                insertProd.ExecuteNonQuery();
            }
        }
            Logger.Log("DatabaseInitializer: Database initialization completed successfully");
        }
        catch (Exception ex)
        {
            Logger.LogError("DatabaseInitializer: Error initializing database", ex);
            throw new Exception($"Error initializing database: {ex.Message}", ex);
        }
    }

    private static void EnsureColumnExists(SqliteConnection connection, string tableName, string columnName, string columnType)
    {
        using var pragmaCmd = connection.CreateCommand();
        pragmaCmd.CommandText = $"PRAGMA table_info({tableName})";
        using var reader = pragmaCmd.ExecuteReader();
        var exists = false;
        while (reader.Read())
        {
            var colName = reader.GetString(1);
            if (string.Equals(colName, columnName, StringComparison.OrdinalIgnoreCase))
            {
                exists = true;
                break;
            }
        }

        if (!exists)
        {
            using var alterCmd = connection.CreateCommand();
            alterCmd.CommandText = $"ALTER TABLE {tableName} ADD COLUMN {columnName} {columnType}";
            alterCmd.ExecuteNonQuery();
        }
    }

    private static string HashPassword(string password)
    {
        // VERY simple hash just for demo; replace with a proper hashing algorithm in real systems
        return Convert.ToBase64String(
            System.Text.Encoding.UTF8.GetBytes(password)
        );
    }
}


