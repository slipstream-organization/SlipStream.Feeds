namespace SlipStream.Feeds.Core.DTOs;

public class PitStopDto
{
    public string DriverCode { get; set; } = string.Empty;
    public int Lap { get; set; }
    public double? PitLane { get; set; }
    public double? Stationary { get; set; }
}
