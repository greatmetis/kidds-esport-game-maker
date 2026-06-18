# GameMaker

GameMaker is a desktop esports event management application built with C#, Avalonia UI, Dapper, and SQL Server. This demonstrates Windows' desktop UI development, object-oriented design, validation, reporting, and deployment-oriented setup for an assessment portfolio.

## Features

- Manage teams, events, and games
- Record and update match results
- Track competition points automatically
- View dashboard summaries and recent results
- Search and filter management screens
- Generate reports and export CSV files

## Project Peek

GameMaker opens with a dashboard that surfaces team, event, game, and result counts together with the current top-performing team. From there, the user can move through dedicated management screens for teams, events, games, and results, using forms to add or update records and tables to search existing data.
![dashboard screenshot](assets/dashboard.png)

The reporting side of the project focuses on practical assessment outcomes rather than visual polish alone. Users can review standings and result history, then export report data to CSV for submission, review, or further analysis outside the app.

![export csv file](assets/export-csv-location.png)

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

- `Database setup`: [database-setup.md](docs/database-setup.md)
- `Application configuration`: [application-configuration.md](docs/application-configuration.md)
- `Build and run`: [build-and-run.md](docs/build-and-run.md)
- `Deployment notes`: [deployment.md](docs/deployment.md)

## Assessment Context

This project was developed for the assessment in a unit of Diploma of IT (advanced programing). The work focuses on object-oriented programming, GUI development, SQL-backed data handling, validation, reporting, desktop build workflow, and deployment preparation.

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
