namespace SlipStream.Feeds.Core.DTOs;

public class OpenF1PitDto
{
    public int DriverNumber { get; set; }
    public int? LapNumber { get; set; }
    public DateTimeOffset? Date { get; set; }
    public double? LaneDuration { get; set; }
    public double? PitDuration { get; set; }
    public double? StopDuration { get; set; }
}
