using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using GameMaker.Data.Models;

namespace GameMaker.Services;

public sealed class ReportService
{
    public const string TeamDetailsByPoints = "Team Details — Ordered by Competition points";
    public const string TeamResultsByEvent = "Team Results — Ordered by Event";
    public const string TeamResultsByTeam = "Team Results — Ordered by Team";

    /// <summary>
    /// Returns the fixed report filter options shown in the Reports panel.
    /// </summary>
    public IReadOnlyList<string> GetReportOptions()
    {
        return [TeamDetailsByPoints, TeamResultsByEvent, TeamResultsByTeam];
    }

    /// <summary>
    /// Builds the team-details report ordered by competition points and then team name.
    /// </summary>
    public IReadOnlyList<TeamDetailsReportRow> BuildTeamDetailsReport(IReadOnlyList<Team> teams)
    {
        return teams
            .OrderByDescending(team => team.CompetitionPoints)
            .ThenBy(team => team.Name)
            .Select(team => new TeamDetailsReportRow
            {
                Id = team.Id,
                Name = team.Name,
                CompetitionPoints = team.CompetitionPoints
            })
            .ToList();
    }

    /// <summary>
    /// Builds the team-results report ordered by event name, then game, then teams.
    /// </summary>
    public IReadOnlyList<TeamResultsByEventReportRow> BuildTeamResultsByEventReport(IReadOnlyList<ResultView> results, string eventName)
    {
        return results
            .Where(result => string.Equals(result.EventName, eventName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(result => result.EventName)
            .ThenBy(result => result.GameName)
            .ThenBy(result => result.TeamAName)
            .ThenBy(result => result.TeamBName)
            .Select(result => new TeamResultsByEventReportRow
            {
                GameName = result.GameName,
                TeamAName = result.TeamAName,
                TeamBName = result.TeamBName,
                Winner = result.WinnerName
            })
            .ToList();
    }

    /// <summary>
    /// Builds the team-results report for one selected team, showing opposition, event, game, and result.
    /// </summary>
    public IReadOnlyList<TeamResultsByTeamReportRow> BuildTeamResultsByTeamReport(IReadOnlyList<ResultView> results, string teamName)
    {
        return results
            .Where(result => string.Equals(result.TeamAName, teamName, StringComparison.OrdinalIgnoreCase)
                             || string.Equals(result.TeamBName, teamName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(result => result.EventName)
            .ThenBy(result => result.GameName)
            .Select(result => new TeamResultsByTeamReportRow
            {
                Opposition = string.Equals(result.TeamAName, teamName, StringComparison.OrdinalIgnoreCase)
                    ? result.TeamBName
                    : result.TeamAName,
                Event = result.EventName,
                Game = result.GameName,
                Result = string.Equals(result.TeamAName, teamName, StringComparison.OrdinalIgnoreCase)
                    ? result.TeamAResult.ToUpperInvariant()
                    : result.TeamBResult.ToUpperInvariant()
            })
            .ToList();
    }

    /// <summary>
    /// Exports the supplied report rows to a CSV file in the target directory and returns the created path.
    /// </summary>
    public async Task<string> ExportToCsvAsync(IEnumerable rows, string filePath, bool includeHeaders = true, IReadOnlyList<string>? preambleLines = null)
    {
        var materializedRows = rows.Cast<object>().ToList();
        if (materializedRows.Count == 0)
        {
            throw new InvalidOperationException("There is no report data to export.");
        }

        var rowType = materializedRows[0].GetType();
        var properties = rowType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var csv = new StringBuilder();

        if (preambleLines != null)
        {
            foreach (var line in preambleLines)
            {
                csv.AppendLine(line);
            }
        }

        if (includeHeaders)
        {
            csv.AppendLine(string.Join(',', properties.Select(property => EscapeCsv(property.Name))));
        }

        foreach (var row in materializedRows)
        {
            var values = properties.Select(property => EscapeCsv(property.GetValue(row)?.ToString() ?? string.Empty));
            csv.AppendLine(string.Join(',', values));
        }

        await File.WriteAllTextAsync(filePath, csv.ToString());
        return filePath;
    }

    /// <summary>
    /// Creates a timestamped CSV file path for the selected report option inside the supplied export directory.
    /// </summary>
    public string BuildExportFilePath(string exportDirectory, string reportOption)
    {
        var slug = reportOption switch
        {
            TeamDetailsByPoints => "team-details-by-points",
            TeamResultsByEvent => "team-results-by-event",
            TeamResultsByTeam => "team-results-by-team",
            _ => "report"
        };

        var fileName = $"{slug}-{DateTime.Now:yyyyMMdd-HHmmss}.csv";
        return Path.Combine(exportDirectory, fileName);
    }

    /// <summary>
    /// Escapes one CSV value so commas, quotes, and line breaks stay valid when opened in spreadsheet tools.
    /// </summary>
    private static string EscapeCsv(string value)
    {
        if (value.Contains('"'))
        {
            value = value.Replace("\"", "\"\"");
        }

        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value}\"";
        }

        return value;
    }
}

public sealed class TeamDetailsReportRow
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int CompetitionPoints { get; set; }
}

public sealed class TeamResultsByEventReportRow
{
    public string GameName { get; set; } = string.Empty;
    public string TeamAName { get; set; } = string.Empty;
    public string TeamBName { get; set; } = string.Empty;
    public string Winner { get; set; } = string.Empty;
}

public sealed class TeamResultsByTeamReportRow
{
    public string Opposition { get; set; } = string.Empty;
    public string Event { get; set; } = string.Empty;
    public string Game { get; set; } = string.Empty;
    public string Result { get; set; } = string.Empty;
}
