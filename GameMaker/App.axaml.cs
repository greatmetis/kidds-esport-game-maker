using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using GameMaker.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace GameMaker;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = CreateStartupWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static MainWindow CreateStartupWindow()
    {
        try
        {
            IConfigurationRoot config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            var configuredConnectionString = config.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(configuredConnectionString))
            {
                throw new InvalidOperationException("\"DefaultConnection\" is missing or empty in appsettings.json.");
            }

            return new MainWindow(
                new DbConnectionFactory(configuredConnectionString),
                config,
                BuildConnectionTarget(configuredConnectionString));
        }
        catch (Exception ex)
        {
            var fallbackWindow = new MainWindow();
            fallbackWindow.ShowDatabaseStartupError(
                "Database startup configuration is invalid. Update appsettings.json with a valid SQL Server connection string.",
                ex.Message);
            return fallbackWindow;
        }
    }

    private static string BuildConnectionTarget(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        var databaseName = string.IsNullOrWhiteSpace(builder.InitialCatalog)
            ? "(default database)"
            : builder.InitialCatalog;

        return $"{builder.DataSource} / {databaseName}";
    }
}
