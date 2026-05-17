# GameMaker

Desktop esports event management application built for the ICTPRG430 / ICTPRG549 assessment.

## Purpose

GameMaker manages:
- teams
- events
- games
- match results
- reports and CSV export

The application is designed to demonstrate object-oriented programming, GUI development, relational database use, validation, reporting, and transactional result saving.

## Technologies

- C#
- .NET 10
- Avalonia UI
- SQLite
- Dapper
- Rider

## Solution Structure

- [GameMaker_L.sln](/Users/metisteng/Documents/TAFE/ICTPRG430_OOP/GameMaker_Learning/GameMaker_L/GameMaker_L.sln)
  - solution file
- [GameMaker](/Users/metisteng/Documents/TAFE/ICTPRG430_OOP/GameMaker_Learning/GameMaker_L/GameMaker)
  - Avalonia desktop UI project
- [GameMaker.Data](/Users/metisteng/Documents/TAFE/ICTPRG430_OOP/GameMaker_Learning/GameMaker_L/GameMaker.Data)
  - class library for database models, schema, and repositories

## Requirements

- .NET 10 SDK
- Rider or another .NET IDE
- macOS or Windows for development

## Database Design

The application uses SQLite with the following main tables:

- `Teams`
- `Events`
- `Games`
- `Results`

Key relationships:
- each result belongs to one event
- each result belongs to one game
- each result stores two participating teams
- team competition points are updated from saved results

## Repository Layer

The data project uses repository classes to keep SQL separate from UI and business logic:

- `TeamRepository`
- `EventRepository`
- `GameRepository`
- `ResultRepository`

These repositories:
- read and write SQLite data through Dapper
- support CRUD operations
- use transactions for result save, update, and delete so result rows and team points stay consistent

## Configuration

- connection string is stored in [appsettings.json](/Users/metisteng/Documents/TAFE/ICTPRG430_OOP/GameMaker_Learning/GameMaker_L/GameMaker/appsettings.json)
- the database file is created in the application base directory at runtime
- exported CSV files are saved in the `Export csv` folder inside the application base directory

