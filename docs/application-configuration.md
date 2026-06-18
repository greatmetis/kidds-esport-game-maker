# Application Configuration

This branch reads its SQL Server connection string from the application settings file.

## Configuration Files

- `GameMaker/appsettings.json` - runtime configuration used by the desktop app
- `deployment/config/appsettings.production.template.json` - safe template for production-style configuration

## Connection String Format

The expected structure is:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER\\SQLEXPRESS;Database=GameMaker;User Id=gamemaker_app;Password=REPLACE_WITH_REAL_PASSWORD;Encrypt=False;TrustServerCertificate=True"
  }
}
```

## Values You Must Update

Replace the placeholder values with your environment settings:

- `YOUR_SERVER\\SQLEXPRESS`
- `GameMaker` if you use a different database name
- `gamemaker_app` if you use a different login
- `REPLACE_WITH_REAL_PASSWORD`

## Recommended Workflow

1. use `deployment/config/appsettings.production.template.json` as the safe reference
2. copy the final values into `GameMaker/appsettings.json`
3. keep tracked configuration sanitized before pushing to GitHub

## Security Note

Do not commit real passwords to the repository.

For a portfolio repository:

- keep committed config files templated or sanitized
- keep real credentials local only
- treat `appsettings.json` as environment-specific even if it is currently tracked
