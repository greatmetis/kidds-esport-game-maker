using System;

namespace GameMaker.Data.Models;

public class Event
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string EventLocation { get; set; } = string.Empty;
    
}