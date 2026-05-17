using System;

namespace GameMaker.Data.Models;

public class ResultView
{
    public string MatchGroupId { get; set; } = string.Empty;
    public int EventId { get; set; }
    public int GameId { get; set; }
    public int TeamAId { get; set; }
    public int TeamBId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public string GameName { get; set; } = string.Empty;
    public string TeamAName { get; set; } = string.Empty;
    public string TeamBName { get; set; } = string.Empty;
    public string TeamAResult { get; set; } = string.Empty;
    public string TeamBResult { get; set; } = string.Empty;

    /// <summary>
    /// Returns the winner name for result-grid display, or Draw when neither team won.
    /// </summary>
    public string WinnerName
    {
        get
        {
            if (TeamAResult == "Win")
            {
                return TeamAName;
            }

            if (TeamBResult == "Win")
            {
                return TeamBName;
            }

            return "Draw";
        }
    }
}
