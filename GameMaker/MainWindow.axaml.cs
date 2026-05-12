using System;
using System.IO;
using Avalonia.Controls;
using GameMaker.Data;
using Microsoft.Extensions.Configuration;

namespace GameMaker;

public partial class MainWindow : Window
{
    private readonly DbConnectionFactory _connectionFactory;
    private readonly DbHelper? _dbHelper;
    private readonly string _exportFolderPath;
    
    // string _dbMessage;
    
    // Constructors
    public MainWindow(DbConnectionFactory factory, IConfiguration config)
    {
        // init UI
        InitializeComponent();
        
        // startup app with injected dependencies
        _connectionFactory = factory;
        _dbHelper = new DbHelper(_connectionFactory);
        _exportFolderPath = Path.Combine(
            AppContext.BaseDirectory,
            config["ApplicationSettings:ExportFolder"] ?? "Exports");
        
        DatabaseStatusText.Text = "DB: Starting database initialisation...";
        StatusText.Text = "DB: CHECKING";
        Opened += MainWindow_Opened;
        
    }

    private async void MainWindow_Opened(object sender, EventArgs e)
    {
        if (!_connectionFactory.TryConnect(out string message))
        {
            DatabaseStatusText.Text = "DB: OFFLINE";
            StatusText.Text = message;
            return;
        }

        try
        {
            // initialise db when the db is connected successfully
            await _dbHelper.InitialiseDatabaseAsync();
            DatabaseStatusText.Text = "DB: CONNECTED";
            StatusText.Text = "Database initialised successfully.";
        }
        catch(Exception ex)
        {
            DatabaseStatusText.Text = "DB: ERROR";
            StatusText.Text = $"Database initialisation failed: {ex.Message}";
        }
    }
}