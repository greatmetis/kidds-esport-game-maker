using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameMaker.Data;
using GameMaker.Data.Models;

namespace GameMaker.Services;

public class ResultService
{
    // Reads and writes result rows through SQL-only repository methods.
    private readonly ResultRepository _repository;

    // Caches the full result history so the UI can refresh without hitting the database for every repaint.
    private List<ResultView> _results = [];

    public ResultService(ResultRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Loads every saved result from the database into the in-memory cache.
    /// </summary>
    public async Task LoadResultsAsync()
    {
        _results = (await _repository.GetAllResultsAsync()).ToList();
    }

    /// <summary>
    /// Returns the cached result history for grid display.
    /// </summary>
    public IReadOnlyList<ResultView> GetResults()
    {
        return _results.ToList();
    }

    /// <summary>
    /// Validates one result entry, saves it through the repository, and refreshes the cached history.
    /// - Validation includes checking for missing fields, same team selected for both sides, and valid match outcome.
    /// </summary>
    public async Task<FormSaveResult> SaveResultAsync(Result result)
    {
        var validationErrors = ValidateResult(result);
        if (validationErrors.Count > 0)
        {
            return FormSaveResult.Failure(validationErrors, "Please fix the validation errors.");
        }

        try
        {
            var matchExists = await _repository.MatchExistsAsync(
                result.EventId,
                result.GameId,
                result.TeamAId,
                result.TeamBId,
                string.IsNullOrWhiteSpace(result.MatchGroupId) ? null : result.MatchGroupId);

            if (matchExists)
            {
                return FormSaveResult.Failure(
                    new Dictionary<string, string>
                    {
                        ["Match"] = "The match has existed."
                    },
                    "The match has existed.");
            }

            var isNewResult = string.IsNullOrWhiteSpace(result.MatchGroupId);
            if (isNewResult)
            {
                result.MatchGroupId = Guid.NewGuid().ToString();
                await _repository.SaveResultAsync(result);
            }
            else
            {
                await _repository.UpdateResultAsync(result);
            }

            await LoadResultsAsync();
            return FormSaveResult.Success(isNewResult
                ? "Result pair saved successfully."
                : "Result pair updated successfully.");
        }
        catch (Exception ex)
        {
            return FormSaveResult.Failure(new Dictionary<string, string>(), $"Failed to save result: {ex.Message}");
        }
    }

    /// <summary>
    /// Deletes one saved result and refreshes the cached history.
    /// </summary>
    public async Task DeleteResultAsync(string matchGroupId)
    {
        await _repository.DeleteResultAsync(matchGroupId);
        await LoadResultsAsync();
    }

    /// <summary>
    /// Returns the current cached result count for dashboard display.
    /// </summary>
    public int GetResultCount()
    {
        return _results.Count;
    }

    /// <summary>
    /// Validates the selected teams, event, game, and match outcome before save.
    /// </summary>
    private static Dictionary<string, string> ValidateResult(Result result)
    {
        var errors = new Dictionary<string, string>();

        if (result.EventId <= 0)
        {
            errors["Event"] = "Please select an event.";
        }

        if (result.GameId <= 0)
        {
            errors["Game"] = "Please select a game.";
        }

        if (result.TeamAId <= 0)
        {
            errors["TeamA"] = "Please select Team 1.";
        }

        if (result.TeamBId <= 0)
        {
            errors["TeamB"] = "Please select Team 2.";
        }

        if (result.TeamAId > 0 && result.TeamBId > 0 && result.TeamAId == result.TeamBId)
        {
            errors["TeamB"] = "Team 1 and Team 2 must be different teams.";
        }

        var validPairs = new[]
        {
            ("Win", "Loss"),
            ("Loss", "Win"),
            ("Draw", "Draw")
        };

        if (!validPairs.Contains((result.TeamAResult, result.TeamBResult)))
        {
            errors["Outcome"] = "Please choose Team 1 win, Team 2 win, or Draw.";
        }

        return errors;
    }
}
