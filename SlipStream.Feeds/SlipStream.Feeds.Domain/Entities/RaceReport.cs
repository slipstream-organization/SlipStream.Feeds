namespace SlipStream.Feeds.Domain.Entities;

public class RaceReport
{
    public Guid RaceId { get; set; }
    public int Laps { get; set; }
    public string Data { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}
