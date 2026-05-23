using Dapper;
using GameMaker.Data.Models;

namespace GameMaker.Data;

public class EventRepository
{
    // Creates SQLite connections for event queries and commands.
    private readonly DbConnectionFactory _connectionFactory;

    public EventRepository(DbConnectionFactory factory)
    {
        _connectionFactory = factory;
    }

    /// <summary>
    /// Reads all events from the database and returns them ordered by date and event name.
    /// </summary>
    public async Task<IReadOnlyList<Event>> GetAllEventsAsync(string? searchTerm = null)
    {
        const string sql = """
                           SELECT Id, Name, Date, EventLocation, IsArchive
                           FROM Events
                           WHERE IsArchive = FALSE
                             AND (@SearchTerm = ''
                               OR Name LIKE '%' || @SearchTerm || '%'
                               OR EventLocation LIKE '%' || @SearchTerm || '%')
                           ORDER BY Date DESC, Name;
                           """;

        await using var conn = _connectionFactory.GetConnection();
        var events = await conn.QueryAsync<Event>(sql, new
        {
            SearchTerm = searchTerm?.Trim() ?? string.Empty
        });

        return events.ToList();
    }

    /// <summary>
    /// Inserts a new event or updates an existing event in the database.
    /// </summary>
    public async Task SaveEventAsync(Event eventItem)
    {
        if (NameExists(eventItem.Name, eventItem.Id == 0 ? null : eventItem.Id))
        {
            throw new InvalidOperationException("Event name already exists. Names are not case sensitive.");
        }

        const string updateSql = """
                                 UPDATE Events
                                 SET Name = @Name,
                                     Date = @Date,
                                     EventLocation = @EventLocation
                                 WHERE Id = @Id;
                                 """;

        const string insertSql = """
                                 INSERT INTO Events (Name, Date, EventLocation)
                                 VALUES (@Name, @Date, @EventLocation);
                                 """;

        await using var conn = _connectionFactory.GetConnection();

        if (eventItem.Id == 0)
        {
            await conn.ExecuteAsync(insertSql, eventItem);
            return;
        }

        await conn.ExecuteAsync(updateSql, eventItem);
    }

    /// <summary>
    /// Deletes an event row from the database using its primary key.
    /// </summary>
    public async Task DeleteEventAsync(int eventId)
    {
        const string sql = """
                           UPDATE Events
                           SET IsArchive = TRUE
                           WHERE Id = @EventId;
                           """;

        await using var conn = _connectionFactory.GetConnection();
        await conn.ExecuteAsync(sql, new { EventId = eventId });
    }

    /// <summary>
    /// Checks whether an event name already exists in the database, ignoring case.
    /// </summary>
    public bool NameExists(string name, int? excludeId = null)
    {
        using var conn = _connectionFactory.GetConnection();
        return conn.ExecuteScalar<int>("""
                                       SELECT COUNT(1)
                                       FROM Events
                                       WHERE UPPER(Name) = UPPER(@Name)
                                         AND IsArchive = FALSE
                                         AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
                                       """, new { Name = name, ExcludeId = excludeId }) > 0;
    }
}
