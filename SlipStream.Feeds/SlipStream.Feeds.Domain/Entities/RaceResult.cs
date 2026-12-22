using SlipStream.Feeds.Domain.Common;

namespace SlipStream.Feeds.Domain.Entities;

public class RaceResult
{
    public Guid Id { get; set; }
    public Guid RaceId { get; set; }
    public SessionKind Kind { get; set; }
    public string DriverId { get; set; } = string.Empty;
    public string TeamId { get; set; } = string.Empty;
    public int? Position { get; set; }
    public int Grid { get; set; }
    public int Laps { get; set; }
    public string Time { get; set; } = string.Empty;
    public Status Status { get; set; }
    public decimal Points { get; set; }
    public bool FastestLap { get; set; }
}