using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Dapper;
namespace GameMaker.Data;

public class DbHelper
{
    // fields
    private readonly DbConnectionFactory _connectionFactory;
    

    // constructor
    
    public DbHelper(DbConnectionFactory factory)
    {
        _connectionFactory =  factory;
    }
    
    /// <summary>
    /// Initialise db by using factory, including
    /// - handle scenario for db is offline, db connected/ db connected with error
    /// - Create the assessment tables when they do not already exist.
    /// </summary>

    public async Task InitialiseDatabaseAsync()
    {
        // database health check and output message for user to understand if there is an issue with the database connection
        try
        {
            using var connection = _connectionFactory.GetConnection();
            Debug.WriteLine("Initializing database...");
            await connection.OpenAsync();
            
            // create tables when it's empty
            const string sql = """
                         PRAGMA foreign_keys = ON;
                            CREATE TABLE IF NOT EXISTS Teams (
                                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                Name TEXT NOT NULL UNIQUE,
                                PrimaryContact TEXT NOT NULL,
                                PrimaryContactPhone TEXT NOT NULL,
                                PrimaryContactEmail TEXT NOT NULL,
                                CompetitionPoints INTEGER NOT NULL DEFAULT 0
                            );
                            
                            CREATE TABLE IF NOT EXISTS Events (
                                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                Name TEXT NOT NULL UNIQUE,
                                Date TEXT NOT NULL,
                                EventLocation TEXT NOT NULL
                            );
                            
                            CREATE TABLE IF NOT EXISTS Games (
                                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                Name TEXT NOT NULL UNIQUE,
                                Type TEXT NOT NULL
                            );
                            
                         """;
            await connection.ExecuteAsync(sql);
        }
        catch(Exception ex)
        {
            Debug.WriteLine($"Failed to initialize database. {ex}");
            throw;
        }
    }
}