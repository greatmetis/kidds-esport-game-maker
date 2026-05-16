using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentValidation.Results;
using GameMaker.Data;
using GameMaker.Data.Models;
using GameMaker.Validator;

namespace GameMaker.Services;

public class GameService
{
    // Reads and writes game rows through SQL-only repository methods.
    private readonly GameRepository _repository;

    // Validates game input before any database save is attempted.
    private readonly GameValidator _gameValidator;

    // Caches the full game list so the UI can filter without hitting the database every time.
    private List<Game> _games = [];
    

    public GameService(GameRepository repository)
    {
        _repository = repository;
        _gameValidator = new GameValidator();
        
    }

    /// <summary>
    /// Loads every game from the database into the in-memory cache.
    /// </summary>
    public async Task LoadGamesAsync()
    {
        _games = (await _repository.GetAllGamesAsync()).ToList();
    }

    /// <summary>
    /// Returns the cached game list and optionally filters it by game name or type.
    /// </summary>
    public IReadOnlyList<Game> GetGames(string? searchTerm = null)
    {
        IEnumerable<Game> query = _games
            .OrderBy(game => game.Name)
            .ThenBy(game => game.Type);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var search = searchTerm.Trim();
            query = query.Where(game =>
                game.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                game.Type.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        return query.ToList();
    }

    /// <summary>
    /// Validates game input, saves it through the repository, and refreshes the cached game list.
    /// </summary>
    public async Task<FormSaveResult> SaveGameAsync(Game game)
    {
        var normalizedGame = NormalizeGame(game);
        var validationResult = _gameValidator.Validate(normalizedGame);
        if (!validationResult.IsValid)
        {
            return FormSaveResult.Failure(MapValidationErrors(validationResult.Errors), "Please fix the validation errors.");
        }

        try
        {
            await _repository.SaveGameAsync(normalizedGame);
            await LoadGamesAsync();
            return FormSaveResult.Success(normalizedGame.Id == 0 ? "Game added successfully." : "Game updated successfully.");
        }
        catch (InvalidOperationException ex)
        {
            return FormSaveResult.Failure(
                new Dictionary<string, string>
                {
                    [nameof(Game.Name)] = ex.Message
                },
                "Please fix the validation errors.");
        }
        catch (Exception ex)
        {
            return FormSaveResult.Failure(new Dictionary<string, string>(), $"Failed to save game: {ex.Message}");
        }
    }

    /// <summary>
    /// Deletes a game through the repository and refreshes the in-memory cache.
    /// </summary>
    public async Task DeleteGameAsync(int gameId)
    {
        await _repository.DeleteGameAsync(gameId);
        await LoadGamesAsync();
    }

    /// <summary>
    /// Returns the current cached game count for dashboard and status display.
    /// </summary>
    public int GetGameCount()
    {
        return _games.Count;
    }

    /// <summary>
    /// Trims text fields before validation and save so the cache and database store clean values.
    /// </summary>
    private static Game NormalizeGame(Game game)
    {
        return new Game
        {
            Id = game.Id,
            Name = game.Name.Trim(),
            Type = game.Type.Trim()
        };
    }

    /// <summary>
    /// Converts validation errors into a simple property-to-message dictionary for the UI layer.
    /// </summary>
    private static Dictionary<string, string> MapValidationErrors(IEnumerable<ValidationFailure> errors)
    {
        return errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(group => group.Key, group => group.First().ErrorMessage);
    }
}
