using SlipStream.Feeds.Domain.Common;

namespace SlipStream.Feeds.Domain.Entities;

public class QualifyingResult
{
    public Guid Id { get; set; }
    public Guid RaceId { get; set; }
    public SessionKind Kind { get; set; }
    public string DriverId { get; set; } = string.Empty;
    public string TeamId { get; set; } = string.Empty;
    public int Position { get; set; }
    public string? Q1 { get; set; }
    public string? Q2 { get; set; }
    public string? Q3 { get; set; }
}