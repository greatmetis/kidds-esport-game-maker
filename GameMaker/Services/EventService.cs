using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentValidation.Results;
using GameMaker.Data;
using GameMaker.Data.Models;
using GameMaker.Validators;

namespace GameMaker.Services;

public class EventService
{
    // Reads and writes event rows through SQL-only repository methods.
    private readonly EventRepository _repository;

    // Validates event input before any database save is attempted.
    private readonly EventValidator _eventValidator;

    // Caches the full event list so the UI can filter without hitting the database every time.
    private List<Event> _events = [];

    public EventService(EventRepository repository)
    {
        _repository = repository;
        _eventValidator = new EventValidator();
    }

    /// <summary>
    /// Loads every event from the database into the in-memory cache.
    /// </summary>
    public async Task LoadEventsAsync()
    {
        _events = (await _repository.GetAllEventsAsync()).ToList();
    }

    /// <summary>
    /// Returns the cached event list and optionally filters it by event name or location.
    /// </summary>
    public IReadOnlyList<Event> GetEvents(string? searchTerm = null)
    {
        IEnumerable<Event> query = _events
            .OrderByDescending(eventItem => eventItem.Date)
            .ThenBy(eventItem => eventItem.Name);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var search = searchTerm.Trim();
            query = query.Where(eventItem =>
                eventItem.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                eventItem.EventLocation.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        return query.ToList();
    }

    /// <summary>
    /// Validates event input, saves it through the repository, and refreshes the cached event list.
    /// </summary>
    public async Task<FormSaveResult> SaveEventAsync(Event eventItem)
    {
        var normalizedEvent = NormalizeEvent(eventItem);
        var validationResult = _eventValidator.Validate(normalizedEvent);

        if (!validationResult.IsValid)
        {
            return FormSaveResult.Failure(MapValidationErrors(validationResult.Errors), "Please fix the validation errors.");
        }

        try
        {
            await _repository.SaveEventAsync(normalizedEvent);
            await LoadEventsAsync();
            return FormSaveResult.Success(normalizedEvent.Id == 0 ? "Event added successfully." : "Event updated successfully.");
        }
        catch (InvalidOperationException ex)
        {
            return FormSaveResult.Failure(
                new Dictionary<string, string>
                {
                    [nameof(Event.Name)] = ex.Message
                },
                "Please fix the validation errors.");
        }
        catch (Exception ex)
        {
            return FormSaveResult.Failure(new Dictionary<string, string>(), $"Failed to save event: {ex.Message}");
        }
    }

    /// <summary>
    /// Deletes an event through the repository and refreshes the in-memory cache.
    /// </summary>
    public async Task DeleteEventAsync(int eventId)
    {
        await _repository.DeleteEventAsync(eventId);
        await LoadEventsAsync();
    }

    /// <summary>
    /// Returns the current cached event count for dashboard and status display.
    /// </summary>
    public int GetEventCount()
    {
        return _events.Count;
    }

    /// <summary>
    /// Trims text fields and preserves the selected date and time before validation and save.
    /// </summary>
    private static Event NormalizeEvent(Event eventItem)
    {
        return new Event
        {
            Id = eventItem.Id,
            Name = eventItem.Name.Trim(),
            Date = eventItem.Date,
            EventLocation = eventItem.EventLocation.Trim()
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
