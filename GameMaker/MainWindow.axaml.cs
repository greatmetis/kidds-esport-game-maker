using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using GameMaker.Data;
using GameMaker.Data.Models;
using GameMaker.Services;
using Microsoft.Extensions.Configuration;

namespace GameMaker;

public partial class MainWindow : Window
{
    
    private readonly DbConnectionFactory? _connectionFactory; // Uses SQLite connections at runtime and stays null in preview mode.
    private readonly DbHelper? _dbHelper; // Creates schema and sample data during startup and stays null in preview mode.
    private readonly string _databasePath = string.Empty;  // Stores the resolved database file path for status display.
    private readonly string _exportFolderPath = string.Empty; // Stores the export folder path for later report features.
    
    private readonly TeamRepository? _teamRepository; // Reads and writes team rows through repository methods and stays null in preview mode.
    private TeamService? _teamService; // Handles and validated team business logic and stays null in preview mode.

    
    private string _modalMode = string.Empty; // Tracks which modal content is currently active so the save button can route to the right handler.
    private int? _editingTeamId; // Stores the currently selected team id when the modal is used for editing an existing row.

    /// <summary>
    /// Creates the window in preview mode so the Avalonia designer can render the UI without runtime services.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();

        DatabaseStatusText.Text = "DB: PREVIEW MODE";
        StatusText.Text = "Designer preview is active.";
        ClockText.Text = DateTime.Now.ToString("HH:mm:ss");
    }

    /// <summary>
    /// Creates the runtime window with its database dependencies and startup configuration.
    /// </summary>
    public MainWindow(DbConnectionFactory factory, IConfiguration config, string databasePath) : this()
    {
        _connectionFactory = factory;
        _dbHelper = new DbHelper(_connectionFactory);
        _databasePath = databasePath;
        _exportFolderPath = Path.Combine(
            AppContext.BaseDirectory,
            config["ApplicationSettings:ExportFolder"] ?? "Exports");

        DatabaseStatusText.Text = "DB: Starting database initialisation...";
        StatusText.Text = "DB: CHECKING";

        _teamRepository = new TeamRepository(_connectionFactory);

        Opened += MainWindow_Opened;
    }

    /// <summary>
    /// Initialises the database and team service when the main window opens at runtime.
    /// </summary>
    private async void MainWindow_Opened(object? sender, EventArgs e)
    {
        if (_connectionFactory == null || _dbHelper == null)
        {
            return;
        }

        if (!_connectionFactory.TryConnect(out string message))
        {
            DatabaseStatusText.Text = "DB: OFFLINE";
            StatusText.Text = message;
            return;
        }

        try
        {
            await _dbHelper.InitialiseDatabaseAsync();
            DatabaseStatusText.Text = "DB: CONNECTED";
            StatusText.Text = $"Database initialised successfully: {_databasePath}";

            _teamService = new TeamService(_teamRepository);
            await _teamService.LoadTeamsAsync();
            await LoadTeamsAsync();
        }
        catch (Exception ex)
        {
            DatabaseStatusText.Text = "DB: ERROR";
            StatusText.Text = $"Database initialisation failed: {ex.Message}";
        }
    }

    /// <summary>
    /// Reloads the currently implemented team UI from the in-memory team cache.
    /// </summary>
    private void RefreshAll(object? sender = null, RoutedEventArgs? e = null)
    {
        _ = LoadTeamsAsync();
    }
    
    // ── Team ─────────────────────────────────────────────────────────────
    /// <summary>
    /// Loads the cached team list into the grid and refreshes dashboard team summary values (Top cards).
    /// </summary>
    private async Task LoadTeamsAsync(string? searchTerm = null)
    {
        if (_teamService == null)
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
    /// Opens the add-event modal placeholder.
    /// </summary>
    private void OpenAddEvent(object? sender, RoutedEventArgs e)
    {
        ModalOverlay.IsVisible = true;
    }

    // ── Game ─────────────────────────────────────────────────────────────
    /// <summary>
    /// Opens the add-game modal placeholder.
    /// </summary>
    private void OpenAddGame(object? sender, RoutedEventArgs e)
    {
        OpenModal("Game", "Add New Game");
    }

    
    // ── Modal ─────────────────────────────────────────────────────────────
    /// <summary>
    /// Placeholder for the delete-confirmation action.
    /// Confirm delete action, it will trigger the delete team method in the service and refresh the team list.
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
        }
    }

    /// <summary>
    /// Placeholder for the delete-cancel action.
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
        if (_teamService == null)
        {
            return;
        }

        switch (_modalMode)
        {
            case "Team":
                var currentTeam = BuildTeamFromForm();
                var saveResult = await _teamService.SaveTeamAsync(currentTeam);
                if (!saveResult.IsSuccess)
                {
                    ShowTeamValidationErrors(saveResult.Errors);
                    StatusText.Text = saveResult.Message;
                    return;
                }
                ShowSelectedTeam(currentTeam);
                ModalOverlay.IsVisible = false;
                _editingTeamId = null;
                ClearTeamForm();
                ClearTeamValidationErrors();
                await LoadTeamsAsync(TeamSearchBox.Text);
                ShowOnly(TeamsPanel);
                StatusText.Text = saveResult.Message;
                break;
        }
    }

    /// <summary>
    /// Opens the shared modal and makes only the relevant form section visible.
    /// </summary>
    private void OpenModal(string mode, string title)
    {
        // Console.WriteLine("Open Modal");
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
        ClearTeamValidationErrors();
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
        ResultsPanel.IsVisible = panel == ResultsPanel;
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
    /// Displays the event view placeholder.
    /// </summary>
    private void ShowEvents(object? sender, RoutedEventArgs e)
    {
        ShowOnly(EventsPanel);
    }

    /// <summary>
    /// Placeholder for the games view.
    /// </summary>
    private void ShowGames(object? sender, RoutedEventArgs e)
    {
    }

    /// <summary>
    /// Displays the results view placeholder.
    /// </summary>
    private void ShowResults(object? sender, RoutedEventArgs e)
    {
        ShowOnly(ResultsPanel);
    }

    /// <summary>
    /// Placeholder for saving paired result data.
    /// </summary>
    private void SaveResultPair(object? sender, RoutedEventArgs e)
    {
    }

    /// <summary>
    /// Placeholder for clearing result entry controls.
    /// </summary>
    private void ClearResultEntry(object? sender, RoutedEventArgs e)
    {
    }

    /// <summary>
    /// Placeholder for deleting a selected result row.
    /// </summary>
    private void DeleteSelectedResult(object? sender, RoutedEventArgs e)
    {
    }

    /// <summary>
    /// Filters the team grid as the user types into the team search box.
    /// </summary>
    private async void TeamSearchBox_OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        await LoadTeamsAsync(TeamSearchBox.Text);
    }

    /// <summary>
    /// Updates the team detail panel when the selected team changes in the grid.
    /// </summary>
    private void TeamsGrid_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        ShowSelectedTeam(TeamsGrid.SelectedItem as Team);
    }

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
        if (team == null)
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
}
