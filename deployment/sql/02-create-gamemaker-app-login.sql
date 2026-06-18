/*
Run this script in SQL Server Management Studio as a SQL Server admin if the
GameMaker app login is missing or its password needs to be reset.

Update the values below before running:
1. Set @DatabaseName if your database uses a different name.
2. Set @AppLogin if you changed the default app login.
3. Replace @AppPassword with the real app password.
*/

USE [master];
GO

DECLARE @DatabaseName sysname = N'GameMaker';
DECLARE @AppLogin sysname = N'gamemaker_app';
DECLARE @AppPassword nvarchar(128) = N'REPLACE_WITH_REAL_PASSWORD';
DECLARE @Sql nvarchar(max);

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = @AppLogin)
BEGIN
    SET @Sql = N'CREATE LOGIN ' + QUOTENAME(@AppLogin) +
        N' WITH PASSWORD = N''' + REPLACE(@AppPassword, '''', '''''') + N''';';
    EXEC (@Sql);
END
ELSE
BEGIN
    SET @Sql = N'ALTER LOGIN ' + QUOTENAME(@AppLogin) +
        N' WITH PASSWORD = N''' + REPLACE(@AppPassword, '''', '''''') + N''';';
    EXEC (@Sql);

    IF EXISTS (SELECT 1 FROM sys.server_principals WHERE name = @AppLogin AND is_disabled = 1)
    BEGIN
        SET @Sql = N'ALTER LOGIN ' + QUOTENAME(@AppLogin) + N' ENABLE;';
        EXEC (@Sql);
    END
END;
GO

DECLARE @DatabaseName sysname = N'GameMaker';
DECLARE @AppLogin sysname = N'gamemaker_app';
DECLARE @Sql nvarchar(max);

SET @Sql = N'USE ' + QUOTENAME(@DatabaseName) + N';
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N''' + REPLACE(@AppLogin, '''', '''''') + N''')
BEGIN
    CREATE USER ' + QUOTENAME(@AppLogin) + N' FOR LOGIN ' + QUOTENAME(@AppLogin) + N';
END;
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::dbo TO ' + QUOTENAME(@AppLogin) + N';';

EXEC (@Sql);
GO
