# Build and Run

This project targets `.NET 10` and builds as an Avalonia desktop application.

## Prerequisites

- .NET 10 SDK
- SQL Server setup completed first
- application configuration updated in `GameMaker/appsettings.json`

## Restore Dependencies

```bash
dotnet restore
```

## Build the Solution

```bash
dotnet build GameMaker_L.sln
```

Current status:

- the solution builds successfully
- the build emits `NU1603` warnings related to preview `Microsoft.Data.SqlClient` dependencies
- there is currently no automated test project in this branch

## Run the Desktop App

```bash
dotnet run --project GameMaker/GameMaker.csproj
```

## Expected Startup Behavior

On startup, the app:

- reads the SQL Server connection string from `GameMaker/appsettings.json`
- attempts to connect to SQL Server
- initializes the required database structure if the target database already exists
- loads teams, events, games, and results into the UI

## How To Confirm Success

After launch:

- the main window should open normally
- the top status area should show a connected database state
- the dashboard should load without the database error notice

If the app shows a database startup error, review:

- the SQL Server instance name
- login credentials
- whether the database and login scripts were run

## CSV Export Location

Report exports are written to the `Export csv` folder under the application base directory at runtime.
