using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using PosApp.Models;

namespace PosApp.Data;

public static class UserRepository
{
    public static IEnumerable<User> GetAll()
    {
        var list = new List<User>();
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, Username, PasswordHash, Role FROM Users ORDER BY Username";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new User
            {
                Id = reader.GetInt32(0),
                Username = reader.GetString(1),
                PasswordHash = reader.GetString(2),
                Role = reader.GetString(3)
            });
        }

        return list;
    }

    public static void Save(User user, string? newPassword = null)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        if (user.Id == 0)
        {
            // New user - password is required
            if (string.IsNullOrWhiteSpace(newPassword))
                throw new ArgumentException("Password is required for new users.");

            cmd.CommandText =
                "INSERT INTO Users (Username, PasswordHash, Role) " +
                "VALUES ($u, $p, $r)";
            cmd.Parameters.AddWithValue("$u", user.Username);
            cmd.Parameters.AddWithValue("$p", HashPassword(newPassword));
            cmd.Parameters.AddWithValue("$r", user.Role);
        }
        else
        {
            // Update existing user
            if (!string.IsNullOrWhiteSpace(newPassword))
            {
                // Update password if provided
                cmd.CommandText =
                    "UPDATE Users SET Username = $u, PasswordHash = $p, Role = $r WHERE Id = $id";
                cmd.Parameters.AddWithValue("$p", HashPassword(newPassword));
            }
            else
            {
                // Keep existing password
                cmd.CommandText =
                    "UPDATE Users SET Username = $u, Role = $r WHERE Id = $id";
            }
            cmd.Parameters.AddWithValue("$id", user.Id);
            cmd.Parameters.AddWithValue("$u", user.Username);
            cmd.Parameters.AddWithValue("$r", user.Role);
        }

        cmd.ExecuteNonQuery();
    }

    public static void Delete(int id)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM Users WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public static bool UsernameExists(string username, int excludeId = 0)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        if (excludeId > 0)
        {
            cmd.CommandText = "SELECT COUNT(*) FROM Users WHERE Username = $u AND Id != $id";
            cmd.Parameters.AddWithValue("$u", username);
            cmd.Parameters.AddWithValue("$id", excludeId);
        }
        else
        {
            cmd.CommandText = "SELECT COUNT(*) FROM Users WHERE Username = $u";
            cmd.Parameters.AddWithValue("$u", username);
        }

        var count = Convert.ToInt32(cmd.ExecuteScalar());
        return count > 0;
    }

    private static string HashPassword(string password)
    {
        return Convert.ToBase64String(
            System.Text.Encoding.UTF8.GetBytes(password)
        );
    }
}

