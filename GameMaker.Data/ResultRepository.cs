using Dapper;
using GameMaker.Data.Models;

namespace GameMaker.Data;

public class ResultRepository
{
    // Creates SQLite connections for result queries and commands.
    private readonly DbConnectionFactory _connectionFactory;

    public ResultRepository(DbConnectionFactory factory)
    {
        _connectionFactory = factory;
    }

    /// <summary>
    /// Reads all saved results with joined event, game, and team names for history display.
    /// </summary>
    public async Task<IReadOnlyList<ResultView>> GetAllResultsAsync()
    {
        const string sql = """
                           SELECT
                               r.MatchGroupId,
                               r.EventId,
                               r.GameId,
                               r.TeamAId,
                               r.TeamBId,
                               e.Name AS EventName,
                               g.Name AS GameName,
                               teamA.Name AS TeamAName,
                               teamB.Name AS TeamBName,
                               r.TeamAResult,
                               r.TeamBResult
                           FROM Results r
                           INNER JOIN Events e ON e.Id = r.EventId
                           INNER JOIN Games g ON g.Id = r.GameId
                           INNER JOIN Teams teamA ON teamA.Id = r.TeamAId
                           INNER JOIN Teams teamB ON teamB.Id = r.TeamBId
                           WHERE r.IsArchive = FALSE
                             AND e.IsArchive = FALSE
                             AND g.IsArchive = FALSE
                             AND teamA.IsArchive = FALSE
                             AND teamB.IsArchive = FALSE
                           ORDER BY r.rowid DESC;
                           """;

        await using var conn = _connectionFactory.GetConnection();
        var results = await conn.QueryAsync<ResultView>(sql);
        return results.ToList();
    }

    /// <summary>
    /// Checks whether the same event, game, and team pairing already exists, regardless of team order.
    /// </summary>
    public async Task<bool> MatchExistsAsync(int eventId, int gameId, int teamAId, int teamBId, string? excludeMatchGroupId = null)
    {
        const string sql = """
                           SELECT COUNT(1)
                           FROM Results
                           WHERE IsArchive = FALSE
                             AND EventId = @EventId
                             AND GameId = @GameId
                             AND (
                                 (TeamAId = @TeamAId AND TeamBId = @TeamBId)
                                 OR
                                 (TeamAId = @TeamBId AND TeamBId = @TeamAId)
                             )
                             AND (@ExcludeMatchGroupId IS NULL OR MatchGroupId <> @ExcludeMatchGroupId);
                           """;

        await using var conn = _connectionFactory.GetConnection();
        var count = await conn.ExecuteScalarAsync<long>(sql, new
        {
            EventId = eventId,
            GameId = gameId,
            TeamAId = teamAId,
            TeamBId = teamBId,
            ExcludeMatchGroupId = excludeMatchGroupId
        });

        return count > 0;
    }

    /// <summary>
    /// Saves one result row and updates both team point totals inside a single transaction.
    /// </summary>
    public async Task SaveResultAsync(Result result)
    {
        const string insertSql = """
                                 INSERT INTO Results (MatchGroupId, EventId, GameId, TeamAId, TeamBId, TeamAResult, TeamBResult)
                                 VALUES (@MatchGroupId, @EventId, @GameId, @TeamAId, @TeamBId, @TeamAResult, @TeamBResult);
                                 """;

        const string updatePointsSql = """
                                       UPDATE Teams
                                       SET CompetitionPoints = CompetitionPoints + @PointsChange
                                       WHERE Id = @TeamId;
                                       """;

        await using var conn = _connectionFactory.GetConnection();
        await conn.OpenAsync();
        await using var transaction = await conn.BeginTransactionAsync();

        try
        {
            await conn.ExecuteAsync(insertSql, result, transaction);

            await conn.ExecuteAsync(updatePointsSql, new
            {
                TeamId = result.TeamAId,
                PointsChange = GetPointsForResult(result.TeamAResult)
            }, transaction);

            await conn.ExecuteAsync(updatePointsSql, new
            {
                TeamId = result.TeamBId,
                PointsChange = GetPointsForResult(result.TeamBResult)
            }, transaction);

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    /// <summary>
    /// Updates one saved result row and recalculates team points inside a single transaction.
    /// </summary>
    public async Task UpdateResultAsync(Result result)
    {
        const string selectSql = """
                                 SELECT MatchGroupId, EventId, GameId, TeamAId, TeamBId, TeamAResult, TeamBResult
                                 FROM Results
                                 WHERE MatchGroupId = @MatchGroupId
                                   AND IsArchive = FALSE;
                                 """;

        const string updateSql = """
                                 UPDATE Results
                                 SET EventId = @EventId,
                                     GameId = @GameId,
                                     TeamAId = @TeamAId,
                                     TeamBId = @TeamBId,
                                     TeamAResult = @TeamAResult,
                                     TeamBResult = @TeamBResult
                                 WHERE MatchGroupId = @MatchGroupId
                                   AND IsArchive = FALSE;
                                 """;

        const string subtractPointsSql = """
                                          UPDATE Teams
                                          SET CompetitionPoints = CompetitionPoints - @PointsChange
                                          WHERE Id = @TeamId;
                                          """;

        const string addPointsSql = """
                                     UPDATE Teams
                                     SET CompetitionPoints = CompetitionPoints + @PointsChange
                                     WHERE Id = @TeamId;
                                     """;

        await using var conn = _connectionFactory.GetConnection();
        await conn.OpenAsync();
        await using var transaction = await conn.BeginTransactionAsync();

        try
        {
            var existingResult = await conn.QuerySingleOrDefaultAsync<Result>(selectSql, new
            {
                result.MatchGroupId
            }, transaction);

            if (existingResult is null)
            {
                await transaction.RollbackAsync();
                throw new InvalidOperationException("The selected result could not be found.");
            }

            await conn.ExecuteAsync(subtractPointsSql, new
            {
                TeamId = existingResult.TeamAId,
                PointsChange = GetPointsForResult(existingResult.TeamAResult)
            }, transaction);

            await conn.ExecuteAsync(subtractPointsSql, new
            {
                TeamId = existingResult.TeamBId,
                PointsChange = GetPointsForResult(existingResult.TeamBResult)
            }, transaction);

            await conn.ExecuteAsync(updateSql, result, transaction);

            await conn.ExecuteAsync(addPointsSql, new
            {
                TeamId = result.TeamAId,
                PointsChange = GetPointsForResult(result.TeamAResult)
            }, transaction);

            await conn.ExecuteAsync(addPointsSql, new
            {
                TeamId = result.TeamBId,
                PointsChange = GetPointsForResult(result.TeamBResult)
            }, transaction);

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    /// <summary>
    /// Deletes one saved result row and reverses its awarded team points inside a single transaction.
    /// </summary>
    public async Task DeleteResultAsync(string matchGroupId)
    {
        const string selectSql = """
                                 SELECT MatchGroupId, EventId, GameId, TeamAId, TeamBId, TeamAResult, TeamBResult
                                 FROM Results
                                 WHERE MatchGroupId = @MatchGroupId
                                   AND IsArchive = FALSE;
                                 """;

        const string deleteSql = """
                                 UPDATE Results
                                 SET IsArchive = TRUE
                                 WHERE MatchGroupId = @MatchGroupId;
                                 """;

        const string updatePointsSql = """
                                       UPDATE Teams
                                       SET CompetitionPoints = CompetitionPoints - @PointsChange
                                       WHERE Id = @TeamId;
                                       """;

        await using var conn = _connectionFactory.GetConnection();
        await conn.OpenAsync();
        await using var transaction = await conn.BeginTransactionAsync();

        try
        {
            var result = await conn.QuerySingleOrDefaultAsync<Result>(selectSql, new { MatchGroupId = matchGroupId }, transaction);
            if (result is null)
            {
                await transaction.RollbackAsync();
                return;
            }

            await conn.ExecuteAsync(updatePointsSql, new
            {
                TeamId = result.TeamAId,
                PointsChange = GetPointsForResult(result.TeamAResult)
            }, transaction);

            await conn.ExecuteAsync(updatePointsSql, new
            {
                TeamId = result.TeamBId,
                PointsChange = GetPointsForResult(result.TeamBResult)
            }, transaction);

            await conn.ExecuteAsync(deleteSql, new { MatchGroupId = matchGroupId }, transaction);

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    /// <summary>
    /// Converts stored match outcomes into competition point changes.
    /// </summary>
    private static int GetPointsForResult(string result)
    {
        return result switch
        {
            "Win" => 2,
            "Draw" => 1,
            _ => 0
        };
    }
}
