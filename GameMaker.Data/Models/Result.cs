using System;

namespace GameMaker.Data.Models;

public class Result
{
    public string MatchGroupId { get; set; } = string.Empty;
    public string TeamAResult { get; set; } = string.Empty;
    public string TeamBResult { get; set; } = string.Empty;
    public bool IsArchive { get; set; } = false;

    // foreign keys
    public int EventId  { get; set; }
    public int GameId  { get; set; }
    public int TeamAId  { get; set; }
    public int TeamBId  { get; set; }
}
