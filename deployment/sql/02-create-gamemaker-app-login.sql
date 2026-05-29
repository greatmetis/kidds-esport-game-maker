:setvar AppLogin gamemaker_app
:setvar AppPassword CHANGE_ME_APP_PASSWORD

USE [master];
GO

DECLARE @LoginName sysname = N'$(AppLogin)';
DECLARE @LoginPassword NVARCHAR(128) = N'$(AppPassword)';

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = @LoginName)
BEGIN
    DECLARE @CreateLoginSql NVARCHAR(MAX) =
        N'CREATE LOGIN ' + QUOTENAME(@LoginName) + N' WITH PASSWORD = ' + QUOTENAME(@LoginPassword, '''') + N';';
    EXEC (@CreateLoginSql);
END;
GO

USE [GameMaker];
GO

DECLARE @UserName sysname = N'$(AppLogin)';

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = @UserName)
BEGIN
    DECLARE @CreateUserSql NVARCHAR(MAX) =
        N'CREATE USER ' + QUOTENAME(@UserName) + N' FOR LOGIN ' + QUOTENAME(@UserName) + N';';
    EXEC (@CreateUserSql);
END;
GO

DECLARE @UserName sysname = N'$(AppLogin)';

DECLARE @GrantSql NVARCHAR(MAX) =
    N'GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::dbo TO ' + QUOTENAME(@UserName) + N';';
EXEC (@GrantSql);
GO
