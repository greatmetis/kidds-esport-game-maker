# Database Setup

This branch uses SQL Server rather than SQLite. Before running the desktop app, create the database schema and the application login.

## Prerequisites

- SQL Server or SQL Server Express
- SQL Server Management Studio or another SQL client
- Admin access to the SQL Server instance

## Included Scripts

- `deployment/sql/01-create-gamemaker-database.sql`
- `deployment/sql/02-create-gamemaker-app-login.sql`
- `deployment/sql/02-create-gamemaker-app-login-sqlcmd.sql`

## Option 1: Run the SSMS Scripts

### 1. Create the database schema

Run:

`deployment/sql/01-create-gamemaker-database.sql`

This script:

- creates the `GameMaker` database if it does not already exist
- creates the `Teams`, `Events`, `Games`, and `Results` tables
- does not insert seed data

### 2. Create or reset the app login

Run:

`deployment/sql/02-create-gamemaker-app-login.sql`

Before running it:

- confirm `@DatabaseName` matches your target database
- confirm `@AppLogin` matches the login name you want to use
- replace `REPLACE_WITH_REAL_PASSWORD` with a real password

This script:

- creates the SQL Server login if it does not already exist
- resets the password if the login already exists
- creates the database user if needed
- grants `SELECT`, `INSERT`, `UPDATE`, and `DELETE` on the `dbo` schema

## Option 2: Run the `sqlcmd` Version

You can also use:

`deployment/sql/02-create-gamemaker-app-login-sqlcmd.sql`

This version is useful for command-line automation. Example:

```powershell
sqlcmd -S localhost -U sa -P "<sa-password>" -d master `
  -v AppDatabase=GameMaker AppLogin=gamemaker_app AppPassword=StrongPass9_Aa `
  -i deployment/sql/02-create-gamemaker-app-login-sqlcmd.sql
```

## Expected Result

After setup:

- the `GameMaker` database exists
- the required tables exist
- the app login exists
- the app login can connect to the database and read/write the `dbo` tables

## Verification

After configuring the application connection string:

1. build and run the app
2. wait for the main window to open
3. check the top status area
4. confirm the app shows a connected database state instead of a database error message

If the app cannot connect, review the connection string and SQL Server instance details in [application-configuration.md](application-configuration.md).
