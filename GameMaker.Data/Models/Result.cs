using System;

namespace GameMaker.Data.Models;

public class Result
{
    public Guid MatchGroupId { get; set; }
    public string TeamAResult { get; set; } = string.Empty;
    public string TeamBResult { get; set; } = string.Empty;
    
    // foreign keys
    public int EventId  { get; set; }
    public int GameId  { get; set; }
    public int TeamAId  { get; set; }
    public int TeamBId  { get; set; }
}