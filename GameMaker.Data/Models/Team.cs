using System;

namespace GameMaker.Data.Models;

public class Team
{
    public int Id { get; set; }
    public string Name { get; set; }  = string.Empty;
    public string PrimaryContact { get; set; } = string.Empty;
    public string PrimaryContactPhone { get; set; } = string.Empty;
    public string PrimaryContactEmail { get; set; } = string.Empty;
    public int CompetitionPoints { get; set; } = 0;
    public bool IsArchive { get; set; } = false;

    /// <summary>
    /// Returns the team name for combo-box display.
    /// </summary>
    public override string ToString()
    {
        return Name;
    }
}
