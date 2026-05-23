using Dapper;
using GameMaker.Data.Models;

namespace GameMaker.Data;

public class GameRepository
{
    // Creates SQLite connections for game queries and commands.
    private readonly DbConnectionFactory _connectionFactory;

    public GameRepository(DbConnectionFactory factory)
    {
        _connectionFactory = factory;
    }

    /// <summary>
    /// Reads all games from the database and returns them ordered by game name.
    /// </summary>
    public async Task<IReadOnlyList<Game>> GetAllGamesAsync(string? searchTerm = null)
    {
        const string sql = """
                           SELECT Id, Name, Type, IsArchive
                           FROM Games
                           WHERE IsArchive = FALSE
                             AND (@SearchTerm = ''
                               OR Name LIKE '%' || @SearchTerm || '%'
                               OR Type LIKE '%' || @SearchTerm || '%')
                           ORDER BY Name, Type;
                           """;

        await using var conn = _connectionFactory.GetConnection();
        var games = await conn.QueryAsync<Game>(sql, new
        {
            SearchTerm = searchTerm?.Trim() ?? string.Empty
        });

        return games.ToList();
    }

    /// <summary>
    /// Inserts a new game or updates an existing game in the database.
    /// </summary>
    public async Task SaveGameAsync(Game game)
    {
        if (NameExists(game.Name, game.Id == 0 ? null : game.Id))
        {
            throw new InvalidOperationException("Game name already exists. Names are not case sensitive.");
        }

        const string updateSql = """
                                 UPDATE Games
                                 SET Name = @Name,
                                     Type = @Type
                                 WHERE Id = @Id;
                                 """;

        const string insertSql = """
                                 INSERT INTO Games (Name, Type)
                                 VALUES (@Name, @Type);
                                 """;

        await using var conn = _connectionFactory.GetConnection();

        if (game.Id == 0)
        {
            await conn.ExecuteAsync(insertSql, game);
            return;
        }

        await conn.ExecuteAsync(updateSql, game);
    }

    /// <summary>
    /// Deletes a game row from the database using its primary key.
    /// </summary>
    public async Task DeleteGameAsync(int gameId)
    {
        const string sql = """
                           UPDATE Games
                           SET IsArchive = TRUE
                           WHERE Id = @GameId;
                           """;

        await using var conn = _connectionFactory.GetConnection();
        await conn.ExecuteAsync(sql, new { GameId = gameId });
    }

    /// <summary>
    /// Checks whether a game name already exists in the database, ignoring case.
    /// </summary>
    public bool NameExists(string name, int? excludeId = null)
    {
        using var conn = _connectionFactory.GetConnection();
        return conn.ExecuteScalar<int>("""
                                       SELECT COUNT(1)
                                       FROM Games
                                       WHERE UPPER(Name) = UPPER(@Name)
                                         AND IsArchive = FALSE
                                         AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
                                       """, new { Name = name, ExcludeId = excludeId }) > 0;
    }
}
