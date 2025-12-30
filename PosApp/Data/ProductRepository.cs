using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using PosApp.Models;

namespace PosApp.Data;

public static class ProductRepository
{
    public static IEnumerable<Product> GetAll()
    {
        var list = new List<Product>();
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Barcode, Description, UnitOfMeasure, Price, Stock FROM Products ORDER BY Name";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Product
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Barcode = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                Description = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                UnitOfMeasure = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                Price = reader.GetDecimal(5),
                Stock = reader.GetInt32(6)
            });
        }

        return list;
    }

    public static void Save(Product product)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        if (product.Id == 0)
        {
            cmd.CommandText =
                "INSERT INTO Products (Name, Barcode, Description, UnitOfMeasure, Price, Stock) " +
                "VALUES ($n, $b, $d, $u, $p, $s)";
        }
        else
        {
            cmd.CommandText =
                "UPDATE Products SET Name = $n, Barcode = $b, Description = $d, UnitOfMeasure = $u, Price = $p, Stock = $s WHERE Id = $id";
            cmd.Parameters.AddWithValue("$id", product.Id);
        }

        cmd.Parameters.AddWithValue("$n", product.Name);
        cmd.Parameters.AddWithValue("$b", string.IsNullOrWhiteSpace(product.Barcode) ? (object)DBNull.Value : product.Barcode);
        cmd.Parameters.AddWithValue("$d", string.IsNullOrWhiteSpace(product.Description) ? (object)DBNull.Value : product.Description);
        cmd.Parameters.AddWithValue("$u", string.IsNullOrWhiteSpace(product.UnitOfMeasure) ? (object)DBNull.Value : product.UnitOfMeasure);
        cmd.Parameters.AddWithValue("$p", product.Price);
        cmd.Parameters.AddWithValue("$s", product.Stock);

        cmd.ExecuteNonQuery();
    }

    public static void Delete(int id)
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM Products WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public static void DeleteAll()
    {
        using var connection = Database.GetConnection();
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM Products";
        cmd.ExecuteNonQuery();
    }
}


