using System;
using System.IO;
using Microsoft.Data.Sqlite;
using PosApp.Helpers;

namespace PosApp.Data;

public static class Database
{
    private static readonly string DbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pos.db");

    public static SqliteConnection GetConnection()
    {
        try
        {
            // Ensure the directory exists
            var dbDir = Path.GetDirectoryName(DbPath);
            if (!string.IsNullOrEmpty(dbDir) && !Directory.Exists(dbDir))
            {
                Directory.CreateDirectory(dbDir);
            }
            
            // Create connection string
            var connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = DbPath
            }.ToString();
            
            // Create and return connection - .NET handles native libraries automatically
            var connection = new SqliteConnection(connectionString);
            return connection;
        }
        catch (Exception ex)
        {
            Logger.LogError("Database: Error creating connection", ex);
            throw;
        }
    }
}
