using Dapper;
using GameMaker.Data.Models;

namespace GameMaker.Data;

public class TeamRepository
{
    // Creates SQLite connections for team queries and commands.
    private readonly DbConnectionFactory _connectionFactory;

    public TeamRepository(DbConnectionFactory factory)
    {
        _connectionFactory = factory;
    }

    /// <summary>
    /// Reads all teams from the database and returns them ordered by points and team name.
    /// </summary>
    public async Task<IReadOnlyList<Team>> GetAllTeamsAsync(string? searchTerm = null)
    {
        const string sql = """
                           SELECT Id, Name, PrimaryContact, PrimaryContactPhone, PrimaryContactEmail, CompetitionPoints,IsArchive
                           FROM Teams
                           WHERE IsArchive = FALSE
                             AND (@SearchTerm = '' OR Name LIKE '%' || @SearchTerm || '%')
                           ORDER BY CompetitionPoints DESC, Name;
                           """;

        await using var conn = _connectionFactory.GetConnection();
        var teams = await conn.QueryAsync<Team>(sql, new
        {
            SearchTerm = searchTerm?.Trim() ?? string.Empty
        });

        return teams.ToList();
    }

    /// <summary>
    /// Inserts a new team or updates an existing team in the database.
    /// </summary>
    public async Task SaveTeamAsync(Team team)
    {
        if (NameExists(team.Name, team.Id == 0 ? null : team.Id))
        {
            throw new InvalidOperationException("Team name already exists. Names are not case sensitive.");
        }

        const string updateSql = """
                               UPDATE Teams
                               SET Name = @Name,
                                   PrimaryContact = @PrimaryContact,
                                   PrimaryContactPhone = @PrimaryContactPhone,
                                   PrimaryContactEmail = @PrimaryContactEmail,
                                   CompetitionPoints = @CompetitionPoints
                               WHERE Id = @Id;
                           """;

        const string insertSql = """
                           INSERT INTO Teams (Name, PrimaryContact, PrimaryContactPhone, PrimaryContactEmail, CompetitionPoints)
                           VALUES (@Name, @PrimaryContact, @PrimaryContactPhone, @PrimaryContactEmail, @CompetitionPoints);
                           """;

        await using var conn = _connectionFactory.GetConnection();

        if (team.Id == 0)
        {
            await conn.ExecuteAsync(insertSql, team);
            return;
        }

        await conn.ExecuteAsync(updateSql, team);
    }

    /// <summary>
    /// Deletes a team row from the database using its primary key.
    /// </summary>
    public async Task DeleteTeamAsync(int teamId)
    {
        const string sql = """
                           UPDATE Teams
                           SET IsArchive = true
                           WHERE Id = @TeamId;
                           """;

        await using var conn = _connectionFactory.GetConnection();
        await conn.ExecuteAsync(sql, new { TeamId = teamId });
    }

    /// <summary>
    /// Checks whether a team name already exists in the database, ignoring case.
    /// </summary>
    public bool NameExists(string name, int? excludeId = null)
    {
        using var conn = _connectionFactory.GetConnection();
        return conn.ExecuteScalar<int>("""
                                       SELECT COUNT(1)
                                       FROM Teams
                                       WHERE UPPER(Name) = UPPER(@Name)
                                         AND IsArchive = FALSE
                                         AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
                                       """, new { Name = name, ExcludeId = excludeId }) > 0;
    }
}
