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
    /// Initialises the SQL Server database and creates the assessment tables when they do not already exist.
    /// </summary>
    public async Task InitialiseDatabaseAsync()
    {
        try
        {
            using var connection = _connectionFactory.GetConnection();
            Debug.WriteLine("Initializing database...");
            await connection.OpenAsync();
            
            const string sql = """
                         IF OBJECT_ID(N'dbo.Teams', N'U') IS NULL
                         BEGIN
                             CREATE TABLE dbo.Teams (
                                 Id INT IDENTITY(1,1) NOT NULL,
                                 Name NVARCHAR(200) NOT NULL,
                                 PrimaryContact NVARCHAR(200) NOT NULL,
                                 PrimaryContactPhone NVARCHAR(50) NOT NULL,
                                 PrimaryContactEmail NVARCHAR(320) NOT NULL,
                                 CompetitionPoints INT NOT NULL CONSTRAINT DF_Teams_CompetitionPoints DEFAULT 0,
                                 CONSTRAINT PK_Teams PRIMARY KEY (Id),
                                 CONSTRAINT UQ_Teams_Name UNIQUE (Name)
                             );
                         END;

                         IF OBJECT_ID(N'dbo.Events', N'U') IS NULL
                         BEGIN
                             CREATE TABLE dbo.Events (
                                 Id INT IDENTITY(1,1) NOT NULL,
                                 Name NVARCHAR(200) NOT NULL,
                                 [Date] DATETIME2 NOT NULL,
                                 EventLocation NVARCHAR(200) NOT NULL,
                                 CONSTRAINT PK_Events PRIMARY KEY (Id),
                                 CONSTRAINT UQ_Events_Name UNIQUE (Name)
                             );
                         END;

                         IF OBJECT_ID(N'dbo.Games', N'U') IS NULL
                         BEGIN
                             CREATE TABLE dbo.Games (
                                 Id INT IDENTITY(1,1) NOT NULL,
                                 Name NVARCHAR(200) NOT NULL,
                                 [Type] NVARCHAR(50) NOT NULL,
                                 CONSTRAINT PK_Games PRIMARY KEY (Id),
                                 CONSTRAINT UQ_Games_Name UNIQUE (Name)
                             );
                         END;

                         IF OBJECT_ID(N'dbo.Results', N'U') IS NULL
                         BEGIN
                             CREATE TABLE dbo.Results (
                                 MatchGroupId NVARCHAR(50) NOT NULL,
                                 EventId INT NOT NULL,
                                 GameId INT NOT NULL,
                                 TeamAId INT NOT NULL,
                                 TeamBId INT NOT NULL,
                                 TeamAResult NVARCHAR(20) NOT NULL,
                                 TeamBResult NVARCHAR(20) NOT NULL,
                                 CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Results_CreatedAt DEFAULT SYSUTCDATETIME(),
                                 CONSTRAINT PK_Results PRIMARY KEY (MatchGroupId),
                                 CONSTRAINT FK_Results_Events FOREIGN KEY (EventId) REFERENCES dbo.Events(Id),
                                 CONSTRAINT FK_Results_Games FOREIGN KEY (GameId) REFERENCES dbo.Games(Id),
                                 CONSTRAINT FK_Results_TeamA FOREIGN KEY (TeamAId) REFERENCES dbo.Teams(Id),
                                 CONSTRAINT FK_Results_TeamB FOREIGN KEY (TeamBId) REFERENCES dbo.Teams(Id)
                             );
                         END;

                         IF OBJECT_ID(N'dbo.Results', N'U') IS NOT NULL
                            AND COL_LENGTH(N'dbo.Results', N'CreatedAt') IS NULL
                         BEGIN
                             ALTER TABLE dbo.Results
                             ADD CreatedAt DATETIME2 NOT NULL
                                 CONSTRAINT DF_Results_CreatedAt_Existing DEFAULT SYSUTCDATETIME();
                         END;
                         """;
            await connection.ExecuteAsync(sql);
            // SeedSampleDataAsync is intentionally disabled for production-aligned startup.
            // Uncomment the next line when you explicitly want local sample data again.
            // await SeedSampleDataAsync();
        }
        catch(Exception ex)
        {
            Debug.WriteLine($"Failed to initialize database. {ex}");
            throw;
        }
    }

    /// <summary>
    /// Adds starter data only when the database is empty.
    /// This stays available for development, but startup leaves it disabled.
    /// </summary>
    public async Task SeedSampleDataAsync()
    {
        await using var conn = _connectionFactory.GetConnection();
        await conn.OpenAsync();

        const string teamSql = """
                               IF NOT EXISTS (SELECT 1 FROM Teams WHERE Name = @Name)
                               BEGIN
                                   INSERT INTO Teams
                                       (Name, PrimaryContact, PrimaryContactPhone, PrimaryContactEmail, CompetitionPoints)
                                   VALUES
                                       (@Name, @PrimaryContact, @PrimaryContactPhone, @PrimaryContactEmail, @CompetitionPoints);
                               END;
                               """;

        const string eventSql = """
                                IF NOT EXISTS (SELECT 1 FROM Events WHERE Name = @Name)
                                BEGIN
                                    INSERT INTO Events
                                        (Name, [Date], EventLocation)
                                    VALUES
                                        (@Name, @Date, @EventLocation);
                                END;
                                """;

        const string gameSql = """
                               IF NOT EXISTS (SELECT 1 FROM Games WHERE Name = @Name)
                               BEGIN
                                   INSERT INTO Games
                                       (Name, [Type])
                                   VALUES
                                       (@Name, @Type);
                               END;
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
