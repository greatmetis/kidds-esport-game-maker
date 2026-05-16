using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Dapper;
using GameMaker.Data.Models;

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

                            CREATE TABLE IF NOT EXISTS Results (
                                MatchGroupId TEXT PRIMARY KEY,
                                EventId INTEGER NOT NULL,
                                GameId INTEGER NOT NULL,
                                TeamAId INTEGER NOT NULL,
                                TeamBId INTEGER NOT NULL,
                                TeamAResult TEXT NOT NULL,
                                TeamBResult TEXT NOT NULL,
                                FOREIGN KEY (EventId) REFERENCES Events(Id),
                                FOREIGN KEY (GameId) REFERENCES Games(Id),
                                FOREIGN KEY (TeamAId) REFERENCES Teams(Id),
                                FOREIGN KEY (TeamBId) REFERENCES Teams(Id)
                            );
                            
                         """;
            await connection.ExecuteAsync(sql);
            
            // seed sample data for testing
            await SeedSampleData();
        }
        catch(Exception ex)
        {
            Debug.WriteLine($"Failed to initialize database. {ex}");
            throw;
        }
    }
    
    /// <summary>
    /// Adds starter data only when the database is empty.
    /// </summary>
    public async Task SeedSampleData()
    {
        using var conn = _connectionFactory.GetConnection();
        await conn.OpenAsync();

        const string teamSql = """
                           INSERT INTO Teams
                               (Name, PrimaryContact, PrimaryContactPhone, PrimaryContactEmail, CompetitionPoints)
                           SELECT
                               @Name, @PrimaryContact, @PrimaryContactPhone, @PrimaryContactEmail, @CompetitionPoints
                           WHERE NOT EXISTS (
                               SELECT 1
                               FROM Teams
                               WHERE Name = @Name
                           );
                           """;

        const string eventSql = """
                           INSERT INTO Events
                               (Name, Date, EventLocation)
                           SELECT
                               @Name, @Date, @EventLocation
                           WHERE NOT EXISTS (
                               SELECT 1
                               FROM Events
                               WHERE Name = @Name
                           );
                           """;

        const string gameSql = """
                          INSERT INTO Games
                              (Name, Type)
                          SELECT
                              @Name, @Type
                          WHERE NOT EXISTS (
                              SELECT 1
                              FROM Games
                              WHERE Name = @Name
                          );
                          """;

        var teams = new List<Team>
        {
            new Team { Name = "Pixel Panthers", PrimaryContact = "Jordan Lee", PrimaryContactPhone = "0412345678", PrimaryContactEmail = "contact@pixelpanthers.gg", CompetitionPoints = 5 },
            new Team { Name = "8-Bit Bandits", PrimaryContact = "Casey Morgan", PrimaryContactPhone = "0423456789", PrimaryContactEmail = "info@8bitbandits.gg", CompetitionPoints = 0 },
        };

        var events = new List<Event>
        {
            new Event { Name = "Spring Showdown 2026", Date = new DateTime(2026, 3, 14), EventLocation = "Brisbane Arena" },
            new Event { Name = "Winter Cup 2026", Date = new DateTime(2026, 7, 11), EventLocation = "Gold Coast Convention Centre" },
            new Event { Name = "Junior Legends Finals", Date = new DateTime(2026, 10, 24), EventLocation = "South Bank Hall" }
        };

        var games = new List<Game>
        {
            new Game { Name = "Rocket League", Type = "Team" },
            new Game { Name = "EA Sports FC 26", Type = "Solo" },
            new Game { Name = "Mario Kart 8 Deluxe", Type = "Solo" }
        };
        
        await conn.ExecuteAsync(teamSql, teams);
        await conn.ExecuteAsync(eventSql, events);
        await conn.ExecuteAsync(gameSql, games);
    }
}
