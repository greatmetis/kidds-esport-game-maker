# Deployment Notes

This assessment includes both desktop build work and deployment preparation. For the portfolio version of the repository, the deployment story is documented, but the README stays focused on the application and engineering work.

## Deployment Assets In This Repo

The repository currently includes:

- SQL Server schema setup scripts in `deployment/sql/`
- an app configuration template in `deployment/config/`
- a placeholder installer file in `deployment/GameMaker-Setup.exe`

## Current Installer Status

`deployment/GameMaker-Setup.exe` is currently not a usable release artifact.

At the time of writing, it is an empty placeholder file and should not be presented as the main way to install the application.

## Recommended Portfolio Approach

For a cleaner GitHub portfolio presentation:

- keep source code, setup steps, and deployment notes in the repository
- publish a real installer through GitHub Releases when one exists
- mention the installer briefly in the README only after it is a real downloadable package

## Intended Deployment Flow

For a Windows deployment scenario, the intended flow is:

1. prepare the SQL Server database using the scripts in `deployment/sql/`
2. configure the application connection string for the target environment
3. build or publish the desktop application
4. package the published output into a real installer
5. distribute the installer separately from the source repository

## Why The Installer Is Not Promoted In README

The main README is kept portfolio-first. It should:

- explain what the project does
- show the technologies and structure
- link to setup and deployment documentation

It should not promote placeholder binaries or unfinished packaging artifacts, because that would weaken the professionalism of the repository presentation.
