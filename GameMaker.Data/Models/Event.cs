using System;

namespace GameMaker.Data.Models;

public class Event
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string EventLocation { get; set; } = string.Empty;
    
    public bool IsArchive { get; set; } = false;

    /// <summary>
    /// Returns the event name and schedule for combo-box display.
    /// </summary>
    public override string ToString()
    {
        return $"{Name} ({Date:dd MMM yyyy h:mm tt})";
    }
}
