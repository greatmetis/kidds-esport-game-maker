using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentValidation;
using FluentValidation.Results;
using GameMaker.Data;
using GameMaker.Data.Models;
using GameMaker.Validators;

namespace GameMaker.Services;

public sealed class TeamSaveResult
{
    public bool IsSuccess { get; }
    public IReadOnlyDictionary<string, string> Errors { get; }
    public string Message { get; }

    private TeamSaveResult(bool isSuccess, Dictionary<string, string> errors, string message)
    {
        IsSuccess = isSuccess;
        Errors = errors;
        Message = message;
    }

    /// <summary>
    /// Creates a successful team save result that the UI can use to refresh the grid and close the modal.
    /// </summary>
    public static TeamSaveResult Success(string message)
    {
        return new TeamSaveResult(true, new Dictionary<string, string>(), message);
    }

    /// <summary>
    /// Creates a failed team save result that contains validation or business-rule messages for the UI.
    /// </summary>
    public static TeamSaveResult Failure(Dictionary<string, string> errors, string message)
    {
        return new TeamSaveResult(false, errors, message);
    }
}

public class TeamService
{
    // Reads and writes team rows through SQL-only repository methods.
    private readonly TeamRepository _repository;

    // Validates team input before any database save is attempted.
    private readonly TeamValidator _teamValidator;

    // Caches the full team list so the UI can filter without hitting the database every time.
    private List<Team> _teams = [];

    public TeamService(TeamRepository repository)
    {
        _repository = repository;
        _teamValidator = new TeamValidator();
    }

    /// <summary>
    /// Loads every team from the database into the in-memory cache.
    /// </summary>
    public async Task LoadTeamsAsync()
    {
        _teams = (await _repository.GetAllTeamsAsync()).ToList();
    }

    /// <summary>
    /// Returns the cached team list and optionally filters it by team name.
    /// </summary>
    public IReadOnlyList<Team> GetTeams(string? searchTerm = null)
    {
        IEnumerable<Team> query = _teams
            .OrderByDescending(team => team.CompetitionPoints)
            .ThenBy(team => team.Name);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var search = searchTerm.Trim();
            query = query.Where(team =>
                team.Name.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        return query.ToList();
    }

    /// <summary>
    /// Validates team input, saves it through the repository, and refreshes the cached team list.
    /// </summary>
    public async Task<TeamSaveResult> SaveTeamAsync(Team team)
    {
        var normalizedTeam = NormalizeTeam(team);
        var validationResult = _teamValidator.Validate(normalizedTeam);

        if (!validationResult.IsValid)
        {
            return TeamSaveResult.Failure(MapValidationErrors(validationResult.Errors), "Please fix the validation errors.");
        }

        try
        {
            await _repository.SaveTeamAsync(normalizedTeam);
            await LoadTeamsAsync();
            return TeamSaveResult.Success(normalizedTeam.Id == 0 ? "Team added successfully." : "Team updated successfully.");
        }
        catch (InvalidOperationException ex)
        {
            return TeamSaveResult.Failure(
                new Dictionary<string, string>
                {
                    [nameof(Team.Name)] = ex.Message
                },
                "Please fix the validation errors.");
        }
        catch (Exception ex)
        {
            return TeamSaveResult.Failure(new Dictionary<string, string>(), $"Failed to save team: {ex.Message}");
        }
    }

    /// <summary>
    /// Returns the current cached team count for dashboard and status display.
    /// </summary>
    public int GetTeamCount()
    {
        return _teams.Count;
    }

    /// <summary>
    /// Returns the top-ranked team from the cache, or null when no teams are loaded.
    /// </summary>
    public Team? GetTopTeam()
    {
        return _teams
            .OrderByDescending(team => team.CompetitionPoints)
            .ThenBy(team => team.Name)
            .FirstOrDefault();
    }

    /// <summary>
    /// Deletes a team through the repository and refreshes the in-memory cache.
    /// </summary>
    public async Task DeleteTeamAsync(int teamId)
    {
        await _repository.DeleteTeamAsync(teamId);
        await LoadTeamsAsync();
    }

    /// <summary>
    /// Trims text fields before validation and save so the cache and database store clean values.
    /// </summary>
    private static Team NormalizeTeam(Team team)
    {
        return new Team
        {
            Id = team.Id,
            Name = team.Name.Trim(),
            PrimaryContact = team.PrimaryContact.Trim(),
            PrimaryContactPhone = team.PrimaryContactPhone.Trim(),
            PrimaryContactEmail = team.PrimaryContactEmail.Trim(),
            CompetitionPoints = team.CompetitionPoints
        };
    }

    /// <summary>
    /// Converts FluentValidation errors into a simple property-to-message dictionary for the UI layer.
    /// </summary>
    private static Dictionary<string, string> MapValidationErrors(IEnumerable<ValidationFailure> errors)
    {
        return errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(group => group.Key, group => group.First().ErrorMessage);
    }
}
