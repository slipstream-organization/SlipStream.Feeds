namespace SlipStream.Feeds.Core.DTOs;

public class OpenF1RaceControlDto
{
    public int? LapNumber { get; set; }
    public DateTimeOffset? Date { get; set; }
    public string? Category { get; set; }
    public string? Flag { get; set; }
    public string? Message { get; set; }
}
