/*
Automation-friendly version of the app-login script.

Example:
sqlcmd -S localhost -U sa -P "<sa-password>" -d master ^
  -v AppDatabase=GameMaker AppLogin=gamemaker_app AppPassword=StrongPass9_Aa ^
  -i 02-create-gamemaker-app-login-sqlcmd.sql
*/

USE [master];
GO

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'$(AppLogin)')
BEGIN
    CREATE LOGIN [$(AppLogin)] WITH PASSWORD = '$(AppPassword)';
END
ELSE
BEGIN
    ALTER LOGIN [$(AppLogin)] WITH PASSWORD = '$(AppPassword)';

    IF EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'$(AppLogin)' AND is_disabled = 1)
    BEGIN
        ALTER LOGIN [$(AppLogin)] ENABLE;
    END
END;
GO

DECLARE @Sql nvarchar(max);

SET @Sql = N'USE [$(AppDatabase)];
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N''$(AppLogin)'')
BEGIN
    CREATE USER [$(AppLogin)] FOR LOGIN [$(AppLogin)];
END;
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::dbo TO [$(AppLogin)];';

EXEC (@Sql);
GO
