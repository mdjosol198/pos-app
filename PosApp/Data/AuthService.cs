using System;
using Microsoft.Data.Sqlite;

namespace PosApp.Data;

public static class AuthService
{
    public static bool ValidateUser(string username, string password, out string role)
    {
        role = string.Empty;
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return false;

        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT PasswordHash, Role FROM Users WHERE Username = $u";
        cmd.Parameters.AddWithValue("$u", username);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
            return false;

        var storedHash = reader.GetString(0);
        var storedRole = reader.GetString(1);
        var incomingHash = HashPassword(password);

        if (!string.Equals(storedHash, incomingHash, StringComparison.Ordinal))
            return false;

        role = storedRole;
        return true;
    }

    private static string HashPassword(string password)
    {
        return Convert.ToBase64String(
            System.Text.Encoding.UTF8.GetBytes(password)
        );
    }
}


