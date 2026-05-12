using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using GameMaker.Data;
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
            // 1. Connect DB
            // Set up configuration to read the connection string from appsettings.json
            IConfigurationRoot config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();
            var connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("\"DefaultConnection\" string not found in the appsettings.json file");
            
            // 2. Inject repo into window repository with connectionString
            // -> pass to main window (create helper and pass to UI)
            desktop.MainWindow = new MainWindow(
                new DbConnectionFactory(connectionString),config);
        }

        base.OnFrameworkInitializationCompleted();
    }
}