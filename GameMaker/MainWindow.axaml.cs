using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;
using GameMaker.Data;
using GameMaker.Data.Models;
using GameMaker.Services;
using Microsoft.Extensions.Configuration;

namespace GameMaker;

public partial class MainWindow : Window
{
    // Uses SQL Server connections at runtime and stays null in preview mode.
    private readonly DbConnectionFactory? _connectionFactory;
    // Creates the SQL Server schema during startup and stays null in preview mode.
    private readonly DbHelper? _dbHelper;
    // Stores the SQL Server target label for status display.
    private readonly string _databaseTarget = string.Empty;
    // Stores the export folder path for later report features.
    private readonly string _exportFolderPath = string.Empty;
    // Reads and writes team rows through repository methods and stays null in preview mode.
    private readonly TeamRepository? _teamRepository;
    // Reads and writes event rows through repository methods and stays null in preview mode.
    private readonly EventRepository? _eventRepository;
    // Reads and writes game rows through repository methods and stays null in preview mode.
    private readonly GameRepository? _gameRepository;
    // Reads and writes result rows through repository methods and stays null in preview mode.
    private readonly ResultRepository? _resultRepository;
    // Handles validated team business logic and stays null in preview mode.CloseCsvModal
    private TeamService? _teamService;
    // Handles validated event business logic and stays null in preview mode.
    private EventService? _eventService;
    // Handles validated game business logic and stays null in preview mode.
    private GameService? _gameService;
    // Handles validated result business logic and stays null in preview mode.
    private ResultService? _resultService;
    // Builds report rows and exports the current report to CSV files.
    private readonly ReportService _reportService = new();
    // Provides the fixed game type options shown in the game modal.
    private static readonly IReadOnlyList<string> GameTypeOptions = ["Team", "Solo"];
    // Tracks which modal content is currently active so the save button can route to the right handler.
    private string _modalMode = string.Empty;
    // Stores the currently selected team id, event id, or game id when the modal is used for editing an existing row.
    private int? _editingTeamId;
    private int? _editingEventId;
    private int? _editingGameId;
    private string? _editingResultId;

    /// <summary>
    /// Creates the window in preview mode so the Avalonia designer can render the UI without runtime services.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
        KeyDown += MainWindow_OnKeyDown;

        DatabaseStatusText.Text = "DB: PREVIEW MODE";
        StatusText.Text = "Designer preview is active.";
        DateText.Text = DateTime.Now.ToString("MMMM dd, yyyy");
        
        // setup static combo box options that are needed in both runtime and preview modes
        GameTypeCombo.ItemsSource = GameTypeOptions;
        GameTypeCombo.SelectedIndex = 0;
        ReportFilterCombo.ItemsSource = _reportService.GetReportOptions();
        ReportFilterCombo.SelectedIndex = 0;
        ReportTeamCombo.ItemsSource = Array.Empty<Team>();
        ReportPathText.Text = $"CSV files export to: {Path.Combine(AppContext.BaseDirectory, "Export csv")}";
    }

    public void ShowDatabaseStartupError(string summaryMessage, string detailMessage)
    {
        ShowDatabaseNotice("DB: CONFIG ERROR", summaryMessage, detailMessage);
    }

    /// <summary>
    /// Creates the runtime window with its database dependencies and startup configuration.
    /// </summary>
    public MainWindow(DbConnectionFactory factory, IConfiguration config, string databaseTarget) : this()
    {
        _connectionFactory = factory;
        _dbHelper = new DbHelper(_connectionFactory);
        _databaseTarget = databaseTarget;
        _exportFolderPath = Path.Combine(AppContext.BaseDirectory, "Export csv");
        ReportPathText.Text = $"CSV files export to: {_exportFolderPath}";

        DatabaseStatusText.Text = "DB: Starting database initialisation...";
        StatusText.Text = "DB: CHECKING";

        _teamRepository = new TeamRepository(_connectionFactory);
        _eventRepository = new EventRepository(_connectionFactory);
        _gameRepository = new GameRepository(_connectionFactory);
        _resultRepository = new ResultRepository(_connectionFactory);
        Opened += MainWindow_Opened;
    }

    /// <summary>
    /// Initialises the database and services when the main window opens at runtime.
    /// </summary>
    private async void MainWindow_Opened(object? sender, EventArgs e)
    {
        if (_connectionFactory is null || _dbHelper is null || _teamRepository is null || _eventRepository is null || _gameRepository is null || _resultRepository is null)
        {
            return;
        }

        if (!_connectionFactory.TryConnect(out string message))
        {
            ShowDatabaseNotice("DB: OFFLINE", message);
            return;
        }

        try
        {
            await _dbHelper.InitialiseDatabaseAsync();
            DatabaseNoticeBorder.IsVisible = false;
            DatabaseStatusText.Text = "DB: CONNECTED";
            StatusText.Text = $"SQL Server database initialised successfully: {_databaseTarget}";

            _teamService = new TeamService(_teamRepository);
            await _teamService.LoadTeamsAsync();

            _eventService = new EventService(_eventRepository);
            await _eventService.LoadEventsAsync();

            _gameService = new GameService(_gameRepository);
            await _gameService.LoadGamesAsync();

            _resultService = new ResultService(_resultRepository);
            await _resultService.LoadResultsAsync();

            LoadResultLookups();
            await LoadTeamsAsync();
            await LoadEventsAsync();
            await LoadGamesAsync();
            await LoadResultsAsync();
        }
        catch (Exception ex)
        {
            ShowDatabaseNotice("DB: ERROR", "Database initialisation failed.", ex.Message);
        }
    }

    private void ShowDatabaseNotice(string status, string summaryMessage, string? detailMessage = null)
    {
        DatabaseStatusText.Text = status;
        StatusText.Text = status;
        DatabaseNoticeBorder.IsVisible = true;
        DatabaseNoticeText.Text = string.IsNullOrWhiteSpace(detailMessage)
            ? summaryMessage
            : $"{summaryMessage}{Environment.NewLine}{detailMessage}";
    }

    /// <summary>
    /// Reloads the implemented team, event, game, and result UI from the in-memory caches.
    /// </summary>
    private void RefreshAll(object? sender = null, RoutedEventArgs? e = null)
    {
        _ = LoadTeamsAsync(TeamSearchBox.Text);
        _ = LoadEventsAsync(EventSearchBox.Text);
        _ = LoadGamesAsync(GameSearchBox.Text);
        _ = LoadResultsAsync();
    }
    
    // ── Team ─────────────────────────────────────────────────────────────
    /// <summary>
    /// Loads the cached team list into the grid and refreshes dashboard team summary values.
    /// </summary>
    private async Task LoadTeamsAsync(string? searchTerm = null)
    {
        if (_teamService is null)
        {
            return;
        }

        var teams = _teamService.GetTeams(searchTerm);
        TeamsGrid.ItemsSource = teams;
        TeamCountText.Text = _teamService.GetTeamCount().ToString();

        var topTeam = _teamService.GetTopTeam();
        TopTeamText.Text = topTeam?.Name ?? "None";
        TopTeamPointsText.Text = topTeam == null
            ? "0 Points"
            : $"{topTeam.CompetitionPoints} Points";

        var selectedTeam = TeamsGrid.SelectedItem as Team ?? teams.FirstOrDefault();
        ShowSelectedTeam(selectedTeam);

        await Task.CompletedTask;
    }

    /// <summary>
    /// Opens the add-team modal and prepares the team form for a new record.
    /// </summary>
    private void OpenAddTeam(object? sender, RoutedEventArgs e)
    {
        _editingTeamId = null;
        OpenModal("Team", "Add New Team");
        ClearTeamForm();
        ClearTeamValidationErrors();
    }

    /// <summary>
    /// Opens the edit-team modal and loads the selected row into the form.
    /// </summary>
    private void EditTeam(object? sender, RoutedEventArgs e)
    {
        if (TeamsGrid.SelectedItem is not Team selectedTeam)
        {
            StatusText.Text = "Please select a team to edit.";
            return;
        }

        _editingTeamId = selectedTeam.Id;
        TeamNameBox.Text = selectedTeam.Name;
        PrimaryContactBox.Text = selectedTeam.PrimaryContact;
        ContactPhoneBox.Text = selectedTeam.PrimaryContactPhone;
        ContactEmailBox.Text = selectedTeam.PrimaryContactEmail;
        CompetitionPointsBox.Value = selectedTeam.CompetitionPoints;
        
        ClearTeamValidationErrors();
        OpenModal("Team", "Edit Team");
    }

    /// <summary>
    /// Opens the delete confirmation for the selected team.
    /// </summary>
    private void DeleteTeam(object? sender, RoutedEventArgs e)
    {
        if (TeamsGrid.SelectedItem is not Team selectedTeam)
        {
            StatusText.Text = "Please select a team to delete.";
            return;
        }

        ConfirmTitleText.Text = "CONFIRM DELETE TEAM";
        ConfirmMessageText.Text = $"Delete team '{selectedTeam.Name}'?";
        ConfirmOverlay.IsVisible = true;
        _modalMode = "Team";
    }

    // ── Event ─────────────────────────────────────────────────────────────
    /// <summary>
    /// Loads the cached event list into the grid and refreshes the dashboard event count.
    /// </summary>
    private async Task LoadEventsAsync(string? searchTerm = null)
    {
        if (_eventService is null)
        {
            return;
        }

        var events = _eventService.GetEvents(searchTerm);
        EventsGrid.ItemsSource = events;
        EventCountText.Text = _eventService.GetEventCount().ToString();

        await Task.CompletedTask;
    }

    /// <summary>
    /// Opens the add-event modal and prepares the event form for a new record.
    /// </summary>
    private void OpenAddEvent(object? sender, RoutedEventArgs e)
    {
        _editingEventId = null;
        OpenModal("Event", "Add New Event");
        ClearEventForm();
        ClearEventValidationErrors();
    }

    /// <summary>
    /// Opens the edit-event modal and loads the selected row into the form.
    /// </summary>
    private void EditEvent(object? sender, RoutedEventArgs e)
    {
        if (EventsGrid.SelectedItem is not Event selectedEvent)
        {
            StatusText.Text = "Please select an event to edit.";
            return;
        }

        _editingEventId = selectedEvent.Id;
        EventNameBox.Text = selectedEvent.Name;
        EventDatePicker.SelectedDate = selectedEvent.Date;
        EventTimePicker.SelectedTime = selectedEvent.Date.TimeOfDay;
        EventLocationBox.Text = selectedEvent.EventLocation;

        ClearEventValidationErrors();
        OpenModal("Event", "Edit Event");
    }

    /// <summary>
    /// Opens the delete confirmation for the selected event.
    /// </summary>
    private void DeleteEvent(object? sender, RoutedEventArgs e)
    {
        if (EventsGrid.SelectedItem is not Event selectedEvent)
        {
            StatusText.Text = "Please select an event to delete.";
            return;
        }

        ConfirmTitleText.Text = "CONFIRM DELETE EVENT";
        ConfirmMessageText.Text = $"Delete event '{selectedEvent.Name}'?";
        ConfirmOverlay.IsVisible = true;
        _modalMode = "Event";
    }

    // ── Game ─────────────────────────────────────────────────────────────
    /// <summary>
    /// Loads the cached game list into the grid and refreshes the dashboard game count.
    /// </summary>
    private async Task LoadGamesAsync(string? searchTerm = null)
    {
        if (_gameService is null)
        {
            return;
        }

        var games = _gameService.GetGames(searchTerm);
        GamesGrid.ItemsSource = games;
        GameCountText.Text = _gameService.GetGameCount().ToString();

        await Task.CompletedTask;
    }

    /// <summary>
    /// Opens the add-game modal and prepares the game form for a new record.
    /// </summary>
    private void OpenAddGame(object? sender, RoutedEventArgs e)
    {
        _editingGameId = null;
        OpenModal("Game", "Add New Game");
        ClearGameForm();
        ClearGameValidationErrors();
    }

    /// <summary>
    /// Opens the edit-game modal and loads the selected row into the form.
    /// </summary>
    private void EditGame(object? sender, RoutedEventArgs e)
    {
        if (GamesGrid.SelectedItem is not Game selectedGame)
        {
            StatusText.Text = "Please select a game to edit.";
            return;
        }

        _editingGameId = selectedGame.Id;
        GameNameBox.Text = selectedGame.Name;
        GameTypeCombo.SelectedItem = GameTypeOptions.FirstOrDefault(option => option.Equals(selectedGame.Type, StringComparison.OrdinalIgnoreCase))
            ?? GameTypeOptions[0];
        

        ClearGameValidationErrors();
        OpenModal("Game", "Edit Game");
    }

    /// <summary>
    /// Opens the delete confirmation for the selected game.
    /// </summary>
    private void DeleteGame(object? sender, RoutedEventArgs e)
    {
        if (GamesGrid.SelectedItem is not Game selectedGame)
        {
            StatusText.Text = "Please select a game to delete.";
            return;
        }

        ConfirmTitleText.Text = "CONFIRM DELETE GAME";
        ConfirmMessageText.Text = $"Delete game '{selectedGame.Name}'?";
        ConfirmOverlay.IsVisible = true;
        _modalMode = "Game";
    }

    // ── Result ─────────────────────────────────────────────────────────────
    /// <summary>
    /// Loads the cached result history into the grid and refreshes the dashboard result count.
    /// </summary>
    private async Task LoadResultsAsync()
    {
        if (_resultService is null)
        {
            return;
        }

        var results = _resultService.GetResults();
        ResultHistoryGrid.ItemsSource = results;
        RecentResultsGrid.ItemsSource = results; // also update the one in dashboard
        ResultCountText.Text = _resultService.GetResultCount().ToString();

        await Task.CompletedTask;
    }

    /// <summary>
    /// Loads event, game, and team combo-box sources for result entry from the cached service data.
    /// </summary>
    private void LoadResultLookups()
    {
        if (_eventService is null || _gameService is null || _teamService is null)
        {
            return;
        }

        ResultEventCombo.ItemsSource = _eventService.GetEvents();
        ResultGameCombo.ItemsSource = _gameService.GetGames();
        ResultTeamOneCombo.ItemsSource = _teamService.GetTeams();
        ResultTeamTwoCombo.ItemsSource = _teamService.GetTeams();
    }

    // ── Modal ─────────────────────────────────────────────────────────────
    /// <summary>
    /// Confirms the delete action for the currently active entity.
    /// </summary>
    private async void ConfirmDelete(object? sender, RoutedEventArgs e)
    {
        if (_teamService is null)
        {
            return;
        }

        switch (_modalMode)
        {
            case "Team":
                if (TeamsGrid.SelectedItem is Team teamToDelete)
                {
                    await _teamService.DeleteTeamAsync(teamToDelete.Id);
                    ConfirmOverlay.IsVisible = false;
                    _editingTeamId = null;
                    await LoadTeamsAsync(TeamSearchBox.Text);
                    StatusText.Text = "Team deleted successfully.";
                }
                break;

            case "Event":
                if (_eventService is null)
                {
                    return;
                }

                if (EventsGrid.SelectedItem is Event eventToDelete)
                {
                    await _eventService.DeleteEventAsync(eventToDelete.Id);
                    ConfirmOverlay.IsVisible = false;
                    _editingEventId = null;
                    await LoadEventsAsync(EventSearchBox.Text);
                    StatusText.Text = "Event deleted successfully.";
                }
                break;

            case "Game":
                if (_gameService is null)
                {
                    return;
                }

                if (GamesGrid.SelectedItem is Game gameToDelete)
                {
                    await _gameService.DeleteGameAsync(gameToDelete.Id);
                    ConfirmOverlay.IsVisible = false;
                    _editingGameId = null;
                    await LoadGamesAsync(GameSearchBox.Text);
                    StatusText.Text = "Game deleted successfully.";
                }
                break;
            case "Result":
                if (_resultService is null)
                {
                    return;
                }

                if (ResultHistoryGrid.SelectedItem is ResultView selectedResult)
                {
                    await _resultService.DeleteResultAsync(selectedResult.MatchGroupId);
                    ConfirmOverlay.IsVisible = false;
                    _editingGameId = null;
                    await _teamService.LoadTeamsAsync();
                    await LoadTeamsAsync(TeamSearchBox.Text);
                    await LoadResultsAsync();
                    LoadResultLookups();
                    ResultStatusText.Text = "Result row deleted successfully.";
                    StatusText.Text = "Result row deleted successfully.";
                }

                break;
        }
    }

    /// <summary>
    /// Cancels the currently visible delete confirmation dialog.
    /// </summary>
    private void CancelDelete(object? sender, RoutedEventArgs e)
    {
        ConfirmOverlay.IsVisible = false;
    }

    /// <summary>
    /// Saves the currently visible modal form, then refreshes the relevant UI when the operation succeeds.
    /// </summary>
    private async void SaveModal(object? sender, RoutedEventArgs e)
    {
        switch (_modalMode)
        {
            case "Team":
                if (_teamService is null) return;

                var currentTeam = BuildTeamFromForm();
                var teamSaveResult = await _teamService.SaveTeamAsync(currentTeam);
                if (!teamSaveResult.IsSuccess)
                {
                    ShowTeamValidationErrors(teamSaveResult.Errors);
                    StatusText.Text = teamSaveResult.Message;
                    return;
                }

                ModalOverlay.IsVisible = false;
                _editingTeamId = null;
                ClearTeamForm();
                ClearTeamValidationErrors();
                await LoadTeamsAsync(TeamSearchBox.Text);
                ShowOnly(TeamsPanel);
                StatusText.Text = teamSaveResult.Message;
                break;

            case "Event":
                if (_eventService is null) return;

                var currentEvent = BuildEventFromForm();
                var eventSaveResult = await _eventService.SaveEventAsync(currentEvent);
                if (!eventSaveResult.IsSuccess)
                {
                    ShowEventValidationErrors(eventSaveResult.Errors);
                    StatusText.Text = eventSaveResult.Message;
                    return;
                }

                ModalOverlay.IsVisible = false;
                _editingEventId = null;
                ClearEventForm();
                ClearEventValidationErrors();
                await LoadEventsAsync(EventSearchBox.Text);
                ShowOnly(EventsPanel);
                StatusText.Text = eventSaveResult.Message;
                break;

            case "Game":
                if (_gameService is null) return;

                var currentGame = BuildGameFromForm();
                var gameSaveResult = await _gameService.SaveGameAsync(currentGame);
                if (!gameSaveResult.IsSuccess)
                {
                    ShowGameValidationErrors(gameSaveResult.Errors);
                    StatusText.Text = gameSaveResult.Message;
                    return;
                }

                ModalOverlay.IsVisible = false;
                _editingGameId = null;
                ClearGameForm();
                ClearGameValidationErrors();
                await LoadGamesAsync(GameSearchBox.Text);
                ShowOnly(GamesPanel);
                StatusText.Text = gameSaveResult.Message;
                break;
            
            case "Result":
                if (_resultService is null) return;
                
                var selectedEvent = ResultEventCombo.SelectedItem as Event;
                var selectedGame = ResultGameCombo.SelectedItem as Game;
                var selectedTeamOne = ResultTeamOneCombo.SelectedItem as Team;
                var selectedTeamTwo = ResultTeamTwoCombo.SelectedItem as Team;

                var result = BuildResultFromForm(selectedEvent, selectedGame, selectedTeamOne, selectedTeamTwo);
                Console.WriteLine(selectedEvent?.Name);
                break;
        }
    }

    /// <summary>
    /// Opens the shared modal and makes only the relevant form section visible.
    /// </summary>
    private void OpenModal(string mode, string title)
    {
        _modalMode = mode;
        ModalTitleText.Text = title;
        TeamForm.IsVisible = mode.Contains("Team");
        EventForm.IsVisible = mode.Contains("Event");
        LocationForm.IsVisible = mode.Contains("Location");
        GameForm.IsVisible = mode.Contains("Game");
        ModalOverlay.IsVisible = true;
    }

    /// <summary>
    /// Closes the shared modal window overlay.
    /// </summary>
    private void CloseModal(object? sender, RoutedEventArgs e)
    {
        ModalOverlay.IsVisible = false;
        _editingTeamId = null;
        _editingEventId = null;
        _editingGameId = null;
        ClearTeamValidationErrors();
        ClearEventValidationErrors();
        ClearGameValidationErrors();
    }

    /// <summary>
    /// Saves the current modal form when Enter is pressed while the modal overlay is open.
    /// </summary>
    private void MainWindow_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (!ModalOverlay.IsVisible || e.Key != Key.Enter)
        {
            return;
        }

        SaveModal(sender, new RoutedEventArgs());
        e.Handled = true;
    }

    // ── UI Global Helpers ─────────────────────────────────────────────────────────────
    /// <summary>
    /// Shows one main content panel and hides the others.
    /// </summary>
    private void ShowOnly(Control panel)
    {
        DashboardPanel.IsVisible = panel == DashboardPanel;
        TeamsPanel.IsVisible = panel == TeamsPanel;
        EventsPanel.IsVisible = panel == EventsPanel;
        GamesPanel.IsVisible = panel == GamesPanel;
        ResultsPanel.IsVisible = panel == ResultsPanel;
        ReportsPanel.IsVisible = panel == ReportsPanel;
        StatusText.Text = "";
    }

    /// <summary>
    /// Displays the dashboard view.
    /// </summary>
    private void ShowDashboard(object? sender, RoutedEventArgs e)
    {
        ShowOnly(DashboardPanel);
    }

    /// <summary>
    /// Displays the team view and refreshes the team grid from the in-memory cache.
    /// </summary>
    private async void ShowTeams(object? sender, RoutedEventArgs e)
    {
        ShowOnly(TeamsPanel);
        await LoadTeamsAsync(TeamSearchBox.Text);
    }

    /// <summary>
    /// Displays the event view and refreshes the event grid from the in-memory cache.
    /// </summary>
    private async void ShowEvents(object? sender, RoutedEventArgs e)
    {
        ShowOnly(EventsPanel);
        await LoadEventsAsync(EventSearchBox.Text);
    }

    /// <summary>
    /// Displays the game view and refreshes the game grid from the in-memory cache.
    /// </summary>
    private async void ShowGames(object? sender, RoutedEventArgs e)
    {
        ShowOnly(GamesPanel);
        await LoadGamesAsync(GameSearchBox.Text);
    }

    /// <summary>
    /// Displays the results view and refreshes the combo-box lookups and result history.
    /// </summary>
    private async void ShowResults(object? sender, RoutedEventArgs e)
    {
        ShowOnly(ResultsPanel);
        LoadResultLookups();
        ResultStatusText.Text = "Select an event, game, and two different teams.";
        await LoadResultsAsync();
    }
    
    private async void ShowReports(object? sender, RoutedEventArgs e)
    {
        ShowOnly(ReportsPanel);
        ReportStatusText.Text = "Choose a report filter, then export the current view to CSV.";
        await LoadReportsAsync();
    }

    /// <summary>
    /// Shows one report subpanel and hides the others.
    /// </summary>
    private void ShowOnlyReportPanel(Control panel)
    {
        TeamDetailsReportPanel.IsVisible = panel == TeamDetailsReportPanel;
        TeamResultsByEventReportPanel.IsVisible = panel == TeamResultsByEventReportPanel;
        TeamResultsByTeamReportPanel.IsVisible = panel == TeamResultsByTeamReportPanel;
    }

    /// <summary>
    /// Loads the currently selected report option into the reports grid.
    /// </summary>
    private async Task LoadReportsAsync()
    {
        if (_teamService is null || _resultService is null || _eventService is null)
        {
            return;
        }
        // load teams and event to dropdowns for relevant reports
        var teams = _teamService.GetTeams();
        var events = _eventService.GetEvents();
        ReportTeamCombo.ItemsSource = teams;
        ReportEventCombo.ItemsSource = events;

        if (ReportTeamCombo.SelectedItem is not Team && teams.Count > 0)
        {
            ReportTeamCombo.SelectedItem = teams[0];
        }

        var reportOption = ReportFilterCombo.SelectedItem as string ?? ReportService.TeamDetailsByPoints;

        switch (reportOption)
        {
            case ReportService.TeamDetailsByPoints:
                ReportTeamCombo.IsVisible = false;
                ShowOnlyReportPanel(TeamDetailsReportPanel);
                TeamDetailsReportGrid.ItemsSource = _reportService.BuildTeamDetailsReport(teams);
                ReportStatusText.Text = "Team details report ordered by competition points.";
                break;

            case ReportService.TeamResultsByEvent:
                ReportTeamCombo.IsVisible = false;
                ReportEventCombo.IsVisible = true;
                ShowOnlyReportPanel(TeamResultsByEventReportPanel);
                // TeamResultsByEventReportGrid.ItemsSource = _reportService.BuildTeamResultsByEventReport(_resultService.GetResults());
                ReportStatusText.Text = "Team results report ordered by event.";
                break;

            case ReportService.TeamResultsByTeam:
                ReportTeamCombo.IsVisible = true;
                ReportEventCombo.IsVisible = false;
                ShowOnlyReportPanel(TeamResultsByTeamReportPanel);
                await LoadTeamResultsByTeamReportAsync();
                break;
        }

        await Task.CompletedTask;
    }

    /// <summary>
    /// Loads the selected-team report heading and rows for the Team Results — Ordered by Team filter.
    /// </summary>
    private async Task LoadTeamResultsByTeamReportAsync()
    {
        if (_resultService is null)
        {
            return;
        }

        if (ReportTeamCombo.SelectedItem is not Team selectedTeam)
        {
            ReportSelectedTeamText.Text = "Select a team";
            TeamResultsByTeamReportGrid.ItemsSource = Array.Empty<TeamResultsByTeamReportRow>();
            ReportStatusText.Text = "Select a team to view its results report.";
            return;
        }

        ReportSelectedTeamText.Text = selectedTeam.Name;
        TeamResultsByTeamReportGrid.ItemsSource = _reportService.BuildTeamResultsByTeamReport(_resultService.GetResults(), selectedTeam.Name);
        ReportStatusText.Text = $"Showing match results for {selectedTeam.Name}.";
        await Task.CompletedTask;
    }

    /// <summary>
    /// Loads the selected-team report heading and rows for the Team Results — Ordered by Team filter.
    /// </summary>
    private async Task LoadTeamResultsByEventAsync()
    {
        if (_resultService is null)
        {
            return;
        }

        if (ReportEventCombo.SelectedItem is not Event selectedEvent)
        {
            ReportSelectedTeamText.Text = "Select an event";
            TeamResultsByEventReportGrid.ItemsSource = Array.Empty<TeamResultsByEventReportRow>();
            ReportStatusText.Text = "Select an event to view its results report.";
            return;
        }
        ReportSelectedEventName.Text = selectedEvent.Name;
        ReportSelectedEventDate.Text = selectedEvent.Date.ToString("dd-MMM-yyyy");
        ReportSelectedEventLocation.Text = selectedEvent.EventLocation;
        TeamResultsByEventReportGrid.ItemsSource = _reportService.BuildTeamResultsByEventReport(_resultService.GetResults(),selectedEvent.Name);
        ReportStatusText.Text = $"Showing match results for {selectedEvent.Name}.";
        await Task.CompletedTask;
        
    }
    
    
    /// <summary>
    /// Reloads the reports grid when the selected report filter changes.
    /// </summary>
    private async void ReportFilterCombo_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        await LoadReportsAsync();
    }

    /// <summary>
    /// Reloads the team-ordered report when a different team is selected.
    /// </summary>
    private async void ReportTeamCombo_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if ((ReportFilterCombo.SelectedItem as string) == ReportService.TeamResultsByTeam)
        {
            await LoadTeamResultsByTeamReportAsync();
        }
    }
    
    /// <summary>
    /// Reloads the team-ordered report when a different team is selected.
    /// </summary>
    private async void ReportEventCombo_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if ((ReportFilterCombo.SelectedItem as string) == ReportService.TeamResultsByEvent)
        {
            await LoadTeamResultsByEventAsync();
        }
    }

    /// <summary>
    /// Exports the currently selected report view to a CSV file in the current app base directory.
    /// </summary>
    private async void ExportCurrentReport(object? sender, RoutedEventArgs e)
    {
        var reportOption = ReportFilterCombo.SelectedItem as string ?? ReportService.TeamDetailsByPoints;
        System.Collections.IEnumerable? currentRows = reportOption switch
        {
            ReportService.TeamDetailsByPoints => TeamDetailsReportGrid.ItemsSource as System.Collections.IEnumerable,
            ReportService.TeamResultsByEvent => TeamResultsByEventReportGrid.ItemsSource as System.Collections.IEnumerable,
            ReportService.TeamResultsByTeam => TeamResultsByTeamReportGrid.ItemsSource as System.Collections.IEnumerable,
            _ => null
        };

        if (currentRows is null)
        {
            ReportStatusText.Text = "There is no report data to export.";
            StatusText.Text = "";
            return;
        }

        Directory.CreateDirectory(_exportFolderPath);
        var exportPath = _reportService.BuildExportFilePath(_exportFolderPath, reportOption);
        List<string>? preambleLines = null;
        // add preamble line for team results by team report && event report to clarify in spreadsheet
        if (reportOption == ReportService.TeamResultsByTeam && ReportTeamCombo.SelectedItem is Team selectedTeam)
        {
            preambleLines =
            [
                $"TEAM : {selectedTeam.Name}"
            ];
        }
        
        if (reportOption == ReportService.TeamResultsByEvent &&
            ReportEventCombo.SelectedItem is Event selectedEvent)
        {
            preambleLines =
            [
                $"EVENT : {selectedEvent.Name}",
                $"DATE : {selectedEvent.Date:dd-MMM-yyyy}",
                $"LOCATION : {selectedEvent.EventLocation}"
            ];
        }
        
        try
        {
            var savedPath = await _reportService.ExportToCsvAsync(currentRows, exportPath, true, preambleLines);
            var fileName = Path.GetFileName(savedPath);
            ReportStatusText.Text = $"CSV exported successfully";
            StatusText.Text = $"CSV file {fileName} exported successfully.";
        }
        catch (Exception ex)
        {
            ReportStatusText.Text = $"CSV export failed.";
            StatusText.Text = $"Error: {ex.Message}";
        }
    }

    /// <summary>
    /// Saves one new or edited result entry after reading the selected event, game, teams, and outcome from the UI.
    /// </summary>
    private async void SaveResultPair(object? sender, RoutedEventArgs e)
    {
        if (_resultService is null || _teamService is null)
        {
            return;
        }

        var selectedEvent = ResultEventCombo.SelectedItem as Event;
        var selectedGame = ResultGameCombo.SelectedItem as Game;
        var selectedTeamOne = ResultTeamOneCombo.SelectedItem as Team;
        var selectedTeamTwo = ResultTeamTwoCombo.SelectedItem as Team;

        var result = BuildResultFromForm(selectedEvent, selectedGame, selectedTeamOne, selectedTeamTwo);
        var saveResult = await _resultService.SaveResultAsync(result);

        if (!saveResult.IsSuccess)
        {
            var message = saveResult.Errors.TryGetValue("Outcome", out var outcomeMessage)
                ? outcomeMessage
                : saveResult.Errors.TryGetValue("Match", out var matchMessage)
                    ? matchMessage
                : saveResult.Errors.Values.FirstOrDefault() ?? saveResult.Message;
            ResultStatusText.Text = message;
            StatusText.Text = "";
            return;
        }

        await _teamService.LoadTeamsAsync();
        await LoadTeamsAsync(TeamSearchBox.Text);
        await LoadResultsAsync();
        LoadResultLookups();
        ClearResultEntry();
        ResultStatusText.Text = saveResult.Message;
        StatusText.Text = saveResult.Message;
    }

    /// <summary>
    /// Clears the selected result-entry controls so another result can be entered.
    /// </summary>
    private void ClearResultEntry(object? sender, RoutedEventArgs e)
    {
        ClearResultEntry();
        ResultStatusText.Text = "Result entry cleared.";
    }

    /// <summary>
    /// Loads the selected saved result row back into the result-entry controls for inline editing.
    /// </summary>
    private async void EditSelectedResult(object? sender, RoutedEventArgs e)
    {
        if (_resultService is null || _teamService is null || _eventService is null || _gameService is null)
        {
            return;
        }
        
        if (ResultHistoryGrid.SelectedItem is not ResultView selectedResult)
        {
            ResultStatusText.Text = "Please select a saved result row to edit.";
            StatusText.Text = "";
            return;
        }
        
        _editingResultId = selectedResult.MatchGroupId;
        LoadSelectedResultIntoForm(selectedResult);
        ResultStatusText.Text = "Editing saved result. Update the values, then click Save.";
        StatusText.Text = "";
        ShowOnly(ResultsPanel);
    }

    /// <summary>
    /// Deletes the selected saved result row and refreshes the related team and result views.
    /// </summary>
    private async void DeleteSelectedResult(object? sender, RoutedEventArgs e)
    {
        if (_resultService is null || _teamService is null)
        {
            return;
        }

        if (ResultHistoryGrid.SelectedItem is not ResultView selectedResult)
        {
            ResultStatusText.Text = "Please select a saved result row to delete.";
            StatusText.Text = "";
            return;
        }
        
        ConfirmTitleText.Text = "CONFIRM DELETE MATCH RESULT";
        ConfirmMessageText.Text = $"Delete the match of '{selectedResult.TeamAName}' vs '{selectedResult.TeamBName}' at {selectedResult.EventName}?";
        ConfirmOverlay.IsVisible = true;
        _modalMode = "Result";
    }

    /// <summary>
    /// Filters the team grid as the user types into the team search box.
    /// </summary>
    private async void TeamSearchBox_OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        await LoadTeamsAsync(TeamSearchBox.Text);
    }
    
    /// <summary>
    /// Clears the team search box and reloads the full cached event list.
    /// </summary>
    private async void ResetTeamFilters(object? sender, RoutedEventArgs e)
    {
        TeamSearchBox.Text = string.Empty;
        await LoadTeamsAsync();
    }

    /// <summary>
    /// Filters the event grid as the user types into the event search box.
    /// </summary>
    private async void EventSearchBox_OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        await LoadEventsAsync(EventSearchBox.Text);
    }

    /// <summary>
    /// Clears the event search box and reloads the full cached event list.
    /// </summary>
    private async void ResetEventFilters(object? sender, RoutedEventArgs e)
    {
        EventSearchBox.Text = string.Empty;
        await LoadEventsAsync();
    }

    /// <summary>
    /// Filters the game grid as the user types into the game search box.
    /// </summary>
    private async void GameSearchBox_OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        await LoadGamesAsync(GameSearchBox.Text);
    }

    /// <summary>
    /// Clears the game search box and reloads the full cached game list.
    /// </summary>
    private async void ResetGameFilters(object? sender, RoutedEventArgs e)
    {
        GameSearchBox.Text = string.Empty;
        await LoadGamesAsync();
    }

    /// <summary>
    /// Updates the team detail panel when the selected team changes in the grid.
    /// </summary>
    private void TeamsGrid_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        ShowSelectedTeam(TeamsGrid.SelectedItem as Team);
    }

    // ── Team Form Helpers ─────────────────────────────────────────────────────────────
    /// <summary>
    /// Builds a Team model from the current team modal form inputs.
    /// </summary>
    private Team BuildTeamFromForm()
    {
        return new Team
        {
            Id = _editingTeamId ?? 0,
            Name = TeamNameBox.Text?.Trim() ?? string.Empty,
            PrimaryContact = PrimaryContactBox.Text?.Trim() ?? string.Empty,
            PrimaryContactPhone = ContactPhoneBox.Text ?? string.Empty,
            PrimaryContactEmail = ContactEmailBox.Text?.Trim() ?? string.Empty,
            CompetitionPoints = Convert.ToInt32(CompetitionPointsBox.Value ?? 0)
        };
    }

    /// <summary>
    /// Clears the team modal inputs so a new team can be entered.
    /// </summary>
    private void ClearTeamForm()
    {
        TeamNameBox.Text = string.Empty;
        PrimaryContactBox.Text = string.Empty;
        ContactPhoneBox.Text = string.Empty;
        ContactEmailBox.Text = string.Empty;
        CompetitionPointsBox.Value = 0;
    }

    /// <summary>
    /// Clears the validation error text blocks shown in the team modal.
    /// </summary>
    private void ClearTeamValidationErrors()
    {
        TeamNameErrorText.Text = string.Empty;
        PrimaryContactErrorText.Text = string.Empty;
        ContactPhoneErrorText.Text = string.Empty;
        ContactEmailErrorText.Text = string.Empty;
        CompetitionPointsErrorText.Text = string.Empty;
    }

    /// <summary>
    /// Maps service-returned validation messages onto the team modal error text blocks.
    /// </summary>
    private void ShowTeamValidationErrors(IReadOnlyDictionary<string, string> errors)
    {
        ClearTeamValidationErrors();

        foreach (var error in errors)
        {
            switch (error.Key)
            {
                case nameof(Team.Name):
                    TeamNameErrorText.Text = error.Value;
                    break;
                case nameof(Team.PrimaryContact):
                    PrimaryContactErrorText.Text = error.Value;
                    break;
                case nameof(Team.PrimaryContactPhone):
                    ContactPhoneErrorText.Text = error.Value;
                    break;
                case nameof(Team.PrimaryContactEmail):
                    ContactEmailErrorText.Text = error.Value;
                    break;
                case nameof(Team.CompetitionPoints):
                    CompetitionPointsErrorText.Text = error.Value;
                    break;
            }
        }
    }

    /// <summary>
    /// Populates the team detail panel with the selected team or resets it when nothing is selected.
    /// </summary>
    private void ShowSelectedTeam(Team? team)
    {
        if (team is null)
        {
            SelectedTeamNameText.Text = "Select a team";
            SelectedTeamContactText.Text = string.Empty;
            SelectedTeamPhoneText.Text = string.Empty;
            SelectedTeamEmailText.Text = string.Empty;
            SelectedTeamPointsText.Text = "0";
            return;
        }

        SelectedTeamNameText.Text = team.Name;
        SelectedTeamContactText.Text = team.PrimaryContact;
        SelectedTeamPhoneText.Text = team.PrimaryContactPhone;
        SelectedTeamEmailText.Text = team.PrimaryContactEmail;
        SelectedTeamPointsText.Text = team.CompetitionPoints.ToString();
    }

    // ── Event Form Helpers ─────────────────────────────────────────────────────────────
    /// <summary>
    /// Builds an Event model from the current event modal form inputs.
    /// </summary>
    private Event BuildEventFromForm()
    {
        var selectedDate = EventDatePicker.SelectedDate?.DateTime.Date ?? default;
        var selectedTime = EventTimePicker.SelectedTime ?? TimeSpan.Zero;

        return new Event
        {
            Id = _editingEventId ?? 0,
            Name = EventNameBox.Text?.Trim() ?? string.Empty,
            Date = selectedDate == default ? default : selectedDate.Add(selectedTime),
            EventLocation = EventLocationBox.Text?.Trim() ?? string.Empty
        };
    }

    /// <summary>
    /// Clears the event modal inputs so a new event can be entered.
    /// </summary>
    private void ClearEventForm()
    {
        EventNameBox.Text = string.Empty;
        EventDatePicker.SelectedDate = null;
        EventTimePicker.SelectedTime = null;
        EventLocationBox.Text = string.Empty;
    }

    /// <summary>
    /// Clears the validation error text blocks shown in the event modal.
    /// </summary>
    private void ClearEventValidationErrors()
    {
        EventNameErrorText.Text = string.Empty;
        EventDateErrorText.Text = string.Empty;
        EventLocationErrorText.Text = string.Empty;
    }

    /// <summary>
    /// Maps service-returned validation messages onto the event modal error text blocks.
    /// </summary>
    private void ShowEventValidationErrors(IReadOnlyDictionary<string, string> errors)
    {
        ClearEventValidationErrors();

        foreach (var error in errors)
        {
            switch (error.Key)
            {
                case nameof(Event.Name):
                    EventNameErrorText.Text = error.Value;
                    break;
                case nameof(Event.Date):
                    EventDateErrorText.Text = error.Value;
                    break;
                case nameof(Event.EventLocation):
                    EventLocationErrorText.Text = error.Value;
                    break;
            }
        }
    }

    // ── Game Form Helpers ─────────────────────────────────────────────────────────────
    /// <summary>
    /// Builds a Game model from the current game modal form inputs.
    /// </summary>
    private Game BuildGameFromForm()
    {
        return new Game
        {
            Id = _editingGameId ?? 0,
            Name = GameNameBox.Text?.Trim() ?? string.Empty,
            Type = GameTypeCombo.SelectedItem as string ?? string.Empty
        };
    }

    /// <summary>
    /// Clears the game modal inputs so a new game can be entered.
    /// </summary>
    private void ClearGameForm()
    {
        GameNameBox.Text = string.Empty;
        GameTypeCombo.SelectedIndex = 0;
    }

    /// <summary>
    /// Clears the validation error text blocks shown in the game modal.
    /// </summary>
    private void ClearGameValidationErrors()
    {
        GameNameErrorText.Text = string.Empty;
        GameTypeErrorText.Text = string.Empty;
    }

    /// <summary>
    /// Maps service-returned validation messages onto the game modal error text blocks.
    /// </summary>
    private void ShowGameValidationErrors(IReadOnlyDictionary<string, string> errors)
    {
        ClearGameValidationErrors();

        foreach (var error in errors)
        {
            switch (error.Key)
            {
                case nameof(Game.Name):
                    GameNameErrorText.Text = error.Value;
                    break;
                case nameof(Game.Type):
                    GameTypeErrorText.Text = error.Value;
                    break;
            }
        }
    }

    // ── Result Form Helpers ─────────────────────────────────────────────────────────────
    /// <summary>
    /// Builds one Result model from the selected result-entry controls, including the current edit id when present.
    /// </summary>
    private Result BuildResultFromForm(Event? selectedEvent, Game? selectedGame, Team? selectedTeamOne, Team? selectedTeamTwo)
    {
        var (teamAResult, teamBResult) = GetSelectedOutcome();

        return new Result
        {
            MatchGroupId = _editingResultId ?? string.Empty,
            EventId = selectedEvent?.Id ?? 0,
            GameId = selectedGame?.Id ?? 0,
            TeamAId = selectedTeamOne?.Id ?? 0,
            TeamBId = selectedTeamTwo?.Id ?? 0,
            TeamAResult = teamAResult,
            TeamBResult = teamBResult
        };
    }

    /// <summary>
    /// Clears the result-entry controls so the next match result starts empty.
    /// </summary>
    private void ClearResultEntry()
    {
        _editingResultId = null;
        ResultEventCombo.SelectedItem = null;
        ResultGameCombo.SelectedItem = null;
        ResultTeamOneCombo.SelectedItem = null;
        ResultTeamTwoCombo.SelectedItem = null;
        TeamOneWinnerRadio.IsChecked = false;
        TeamTwoWinnerRadio.IsChecked = false;
        DrawRadio.IsChecked = false;
        ResultPreviewText.Text = "Winner gets +2. Draw gives both teams +1.";
    }

    /// <summary>
    /// Loads one saved result row back into the result-entry controls so it can be edited inline.
    /// </summary>
    private void LoadSelectedResultIntoForm(ResultView selectedResult)
    {
        if (_teamService is null || _eventService is null || _gameService is null)
        {
            return;
        }

        ResultEventCombo.SelectedItem = _eventService.GetEvents().FirstOrDefault(eventItem => eventItem.Id == selectedResult.EventId);
        ResultGameCombo.SelectedItem = _gameService.GetGames().FirstOrDefault(gameItem => gameItem.Id == selectedResult.GameId);
        ResultTeamOneCombo.SelectedItem = _teamService.GetTeams().FirstOrDefault(team => team.Id == selectedResult.TeamAId);
        ResultTeamTwoCombo.SelectedItem = _teamService.GetTeams().FirstOrDefault(team => team.Id == selectedResult.TeamBId);

        TeamOneWinnerRadio.IsChecked = selectedResult.TeamAResult == "Win";
        TeamTwoWinnerRadio.IsChecked = selectedResult.TeamBResult == "Win";
        DrawRadio.IsChecked = selectedResult.TeamAResult == "Draw" && selectedResult.TeamBResult == "Draw";
        ResultPreviewText.Text = "Editing the selected match result.";
    }

    /// <summary>
    /// Converts the selected radio button state into the paired team outcomes that will be stored.
    /// </summary>
    private (string TeamAResult, string TeamBResult) GetSelectedOutcome()
    {
        if (TeamOneWinnerRadio.IsChecked == true)
        {
            return ("Win", "Loss");
        }

        if (TeamTwoWinnerRadio.IsChecked == true)
        {
            return ("Loss", "Win");
        }

        if (DrawRadio.IsChecked == true)
        {
            return ("Draw", "Draw");
        }

        return (string.Empty, string.Empty);
    }
}
