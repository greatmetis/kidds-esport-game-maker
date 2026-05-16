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
                           ORDER BY r.rowid DESC;
                           """;

        await using var conn = _connectionFactory.GetConnection();
        var results = await conn.QueryAsync<ResultView>(sql);
        return results.ToList();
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
    /// Deletes one saved result row and reverses its awarded team points inside a single transaction.
    /// </summary>
    public async Task DeleteResultAsync(string matchGroupId)
    {
        const string selectSql = """
                                 SELECT MatchGroupId, EventId, GameId, TeamAId, TeamBId, TeamAResult, TeamBResult
                                 FROM Results
                                 WHERE MatchGroupId = @MatchGroupId;
                                 """;

        const string deleteSql = """
                                 DELETE FROM Results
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
