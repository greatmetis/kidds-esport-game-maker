using System;
using Microsoft.Data.SqlClient;

namespace GameMaker.Data;

public class DbConnectionFactory
{
    // fields
    private readonly string _connectionString;
    
    // constructor
    public DbConnectionFactory(string connectionString)
    {
        // Console.WriteLine("Attempting to connect to the database...");
        _connectionString = connectionString;
    }
    
    
    /// <summary>
    /// Opens a new SQL Server connection for repository operations.
    /// </summary>
    public SqlConnection GetConnection()
    {
        return new SqlConnection(_connectionString);
    }
    
    /// <summary>
    /// Checks whether the application can connect to the configured SQL Server database.
    /// </summary>
    /// <param name="message">A success or error message that can be shown in the user interface.</param>
    /// <returns>True when the database connection opens successfully; otherwise, false.</returns>
    public bool TryConnect(out string message)
    {
        try
        {
            using var connection = GetConnection(); // with `using`, C# automatically disposes it when the method ends, even if an exception occurs.
            connection.Open();
            message = "SQL Server connection successful.";
            return true;
        }
        catch (SqlException ex)
        {
            message = $"SQL Server connection could not be established. {ex.Message}";
            return false;
        }
        catch(Exception ex)
        {
            // handle error later
            message = $"SQL Server connection failed. {ex.Message}";
            return false;
        }
    }
    
}
