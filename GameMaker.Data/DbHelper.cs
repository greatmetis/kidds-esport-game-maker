using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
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
            // Debug.WriteLine("Initializing database...");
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
                                CompetitionPoints INTEGER NOT NULL DEFAULT 0,
                                IsArchive BOOLEAN DEFAULT FALSE
                            );
                            
                            CREATE TABLE IF NOT EXISTS Events (
                                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                Name TEXT NOT NULL UNIQUE,
                                Date TEXT NOT NULL,
                                EventLocation TEXT NOT NULL,
                                IsArchive BOOLEAN DEFAULT FALSE
                            );
                            
                            CREATE TABLE IF NOT EXISTS Games (
                                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                Name TEXT NOT NULL UNIQUE,
                                Type TEXT NOT NULL,
                                IsArchive BOOLEAN DEFAULT FALSE
                            );

                            CREATE TABLE IF NOT EXISTS Results (
                                MatchGroupId TEXT PRIMARY KEY,
                                EventId INTEGER NOT NULL,
                                GameId INTEGER NOT NULL,
                                TeamAId INTEGER NOT NULL,
                                TeamBId INTEGER NOT NULL,
                                TeamAResult TEXT NOT NULL,
                                TeamBResult TEXT NOT NULL,
                                IsArchive BOOLEAN DEFAULT FALSE,
                                FOREIGN KEY (EventId) REFERENCES Events(Id),
                                FOREIGN KEY (GameId) REFERENCES Games(Id),
                                FOREIGN KEY (TeamAId) REFERENCES Teams(Id),
                                FOREIGN KEY (TeamBId) REFERENCES Teams(Id)
                            );
                            
                         """;
            await connection.ExecuteAsync(sql);
            await EnsureArchiveColumnsAsync(connection);
            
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
    /// Adds the archive flag to older databases that were created before soft delete support existed.
    /// </summary>
    private static async Task EnsureArchiveColumnsAsync(System.Data.Common.DbConnection connection)
    {
        await EnsureArchiveColumnAsync(connection, "Teams");
        await EnsureArchiveColumnAsync(connection, "Events");
        await EnsureArchiveColumnAsync(connection, "Games");
        await EnsureArchiveColumnAsync(connection, "Results");
    }

    /// <summary>
    /// Adds the archive flag to one table when it is missing.
    /// </summary>
    private static async Task EnsureArchiveColumnAsync(System.Data.Common.DbConnection connection, string tableName)
    {
        var columns = await connection.QueryAsync<string>($"SELECT name FROM pragma_table_info('{tableName}');");
        if (!columns.Contains("IsArchive", StringComparer.OrdinalIgnoreCase))
        {
            await connection.ExecuteAsync($"ALTER TABLE {tableName} ADD COLUMN IsArchive BOOLEAN NOT NULL DEFAULT FALSE;");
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

        const string teamIdSql = """
                             SELECT Id
                             FROM Teams
                             WHERE Name = @Name;
                             """;

        const string eventIdSql = """
                              SELECT Id
                              FROM Events
                              WHERE Name = @Name;
                              """;

        const string gameIdSql = """
                             SELECT Id
                             FROM Games
                             WHERE Name = @Name;
                             """;

        const string resultSql = """
                            INSERT INTO Results
                                (MatchGroupId, EventId, GameId, TeamAId, TeamBId, TeamAResult, TeamBResult)
                            SELECT
                                @MatchGroupId, @EventId, @GameId, @TeamAId, @TeamBId, @TeamAResult, @TeamBResult
                            WHERE NOT EXISTS (
                                SELECT 1
                                FROM Results
                                WHERE MatchGroupId = @MatchGroupId
                            );
                            """;

        const string updatePointsSql = """
                                  UPDATE Teams
                                  SET CompetitionPoints = CompetitionPoints + @PointsChange
                                  WHERE Id = @TeamId;
                                  """;

        var teams = new List<Team>
        {
            new Team { Name = "Pixel Panthers", PrimaryContact = "Jordan Lee", PrimaryContactPhone = "0412345678", PrimaryContactEmail = "contact@pixelpanthers.gg", CompetitionPoints = 0 },
            new Team { Name = "8-Bit Bandits", PrimaryContact = "Casey Morgan", PrimaryContactPhone = "0423456789", PrimaryContactEmail = "info@8bitbandits.gg", CompetitionPoints = 0 },
            new Team { Name = "Shadow Serpents", PrimaryContact = "Riley Cooper", PrimaryContactPhone = "0434567890", PrimaryContactEmail = "hello@shadowserpents.gg", CompetitionPoints = 0 },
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

        var seededResults = new[]
        {
            new
            {
                MatchGroupId = "seed-spring-showdown-pixel-vs-8bit",
                EventName = "Spring Showdown 2026",
                GameName = "Rocket League",
                TeamAName = "Pixel Panthers",
                TeamBName = "8-Bit Bandits",
                TeamAResult = "Win",
                TeamBResult = "Loss"
            },
            new
            {
                MatchGroupId = "seed-winter-cup-pixel-vs-shadow",
                EventName = "Winter Cup 2026",
                GameName = "EA Sports FC 26",
                TeamAName = "Pixel Panthers",
                TeamBName = "Shadow Serpents",
                TeamAResult = "Draw",
                TeamBResult = "Draw"
            },
            new
            {
                MatchGroupId = "seed-junior-finals-shadow-vs-8bit",
                EventName = "Junior Legends Finals",
                GameName = "Mario Kart 8 Deluxe",
                TeamAName = "Shadow Serpents",
                TeamBName = "8-Bit Bandits",
                TeamAResult = "Win",
                TeamBResult = "Loss"
            }
        };

        foreach (var seededResult in seededResults)
        {
            var eventId = await conn.ExecuteScalarAsync<int>(eventIdSql, new { Name = seededResult.EventName });
            var gameId = await conn.ExecuteScalarAsync<int>(gameIdSql, new { Name = seededResult.GameName });
            var teamAId = await conn.ExecuteScalarAsync<int>(teamIdSql, new { Name = seededResult.TeamAName });
            var teamBId = await conn.ExecuteScalarAsync<int>(teamIdSql, new { Name = seededResult.TeamBName });

            var inserted = await conn.ExecuteAsync(resultSql, new
            {
                seededResult.MatchGroupId,
                EventId = eventId,
                GameId = gameId,
                TeamAId = teamAId,
                TeamBId = teamBId,
                seededResult.TeamAResult,
                seededResult.TeamBResult
            });

            if (inserted == 0)
            {
                continue;
            }

            await conn.ExecuteAsync(updatePointsSql, new
            {
                TeamId = teamAId,
                PointsChange = GetPointsForResult(seededResult.TeamAResult)
            });

            await conn.ExecuteAsync(updatePointsSql, new
            {
                TeamId = teamBId,
                PointsChange = GetPointsForResult(seededResult.TeamBResult)
            });
        }
    }

    /// <summary>
    /// Converts stored match outcomes into competition point changes.
    /// </summary>
    private static int GetPointsForResult(string result)
    {
        return result switch
        {
            "Win" => 2,
            "Draw" => 1,
            _ => 0
        };
    }
}
