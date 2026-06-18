# GameMaker

GameMaker is a desktop esports event management application built with C#, Avalonia UI, Dapper, and SQL Server. This `mssql` branch represents the SQL Server version of the project and demonstrates desktop UI development, object-oriented design, validation, reporting, and deployment-oriented setup for an assessment portfolio.

## Features

- Manage teams, events, and games
- Record and update match results
- Track competition points automatically
- View dashboard summaries and recent results
- Search and filter management screens
- Generate reports and export CSV files

## Tech Stack

- C#
- .NET 10
- Avalonia UI
- Dapper
- Microsoft.Data.SqlClient
- SQL Server / SQL Server Express
- FluentValidation

## Solution Structure

- `GameMaker_L.sln` - solution entry point
- `GameMaker/` - Avalonia desktop UI project
- `GameMaker.Data/` - data models, repositories, and SQL Server connection logic
- `deployment/sql/` - SQL Server setup scripts
- `deployment/config/` - safe configuration template files

## Documentation

- `Database setup`: [docs/database-setup.md](docs/database-setup.md)
- `Application configuration`: [docs/application-configuration.md](docs/application-configuration.md)
- `Build and run`: [docs/build-and-run.md](docs/build-and-run.md)
- `Deployment notes`: [docs/deployment.md](docs/deployment.md)

## Assessment Context

This project was developed for the ICTPRG430 / ICTPRG549 assessment. The work focuses on object-oriented programming, GUI development, SQL-backed data handling, validation, reporting, desktop build workflow, and deployment preparation.

## Known Limitations

- This branch is the SQL Server version, not the earlier SQLite version.
- `dotnet build GameMaker_L.sln` currently succeeds, but emits `NU1603` warnings from preview `Microsoft.Data.SqlClient` dependency resolution.
- There is currently no automated test project in this branch.
- `deployment/GameMaker-Setup.exe` is currently an empty placeholder file and is not a usable release artifact.

## Future Improvements

- Add automated tests for business logic and repository behavior
- Replace preview package dependencies with stable equivalents when available
- Publish a real Windows installer through GitHub Releases
- Improve deployment automation and credential handling
