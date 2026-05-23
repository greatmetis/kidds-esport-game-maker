namespace GameMaker.Data.Models;

public class Game
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Team / Solo
    public bool IsArchive { get; set; } = false;

    /// <summary>
    /// Returns the game name for combo-box display.
    /// </summary>
    public override string ToString()
    {
        return Name;
    }
}
