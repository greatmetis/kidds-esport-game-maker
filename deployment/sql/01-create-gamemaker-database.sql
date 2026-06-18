/*
Run this script in SQL Server Management Studio as a SQL Server admin if the
GameMaker database or tables are missing.

This script creates an empty GameMaker database schema only. It does not add
any seed data.
*/

IF DB_ID(N'GameMaker') IS NULL
BEGIN
    CREATE DATABASE [GameMaker];
END;
GO

USE [GameMaker];
GO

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
GO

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
GO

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
GO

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
GO
