using System;
using System.IO;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using GameMaker.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.Sqlite;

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
            // 1. Connect DB
            // Set up configuration to read the connection string from appsettings.json
            IConfigurationRoot config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();
            
            // 2. Change DbFile path to ensure it will be added in the same directory as the main app
            var configuredConnectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("\"DefaultConnection\" string not found in the appsettings.json file");
            
            var appDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GameMaker");
            Directory.CreateDirectory(appDataFolder);

            var dbFilePath = Path.Combine(appDataFolder, "kidd.esport.db");
            var connectionStringBuilder = new SqliteConnectionStringBuilder
            {
                DataSource = dbFilePath,
                Mode = SqliteOpenMode.ReadWriteCreate
            };
            
            // Inject Db into the main window to display in UI
            desktop.MainWindow = new MainWindow(
                new DbConnectionFactory(connectionStringBuilder.ToString()),
                config,
                dbFilePath);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
