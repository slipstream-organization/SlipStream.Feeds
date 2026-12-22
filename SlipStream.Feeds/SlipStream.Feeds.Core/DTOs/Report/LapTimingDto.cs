namespace SlipStream.Feeds.Core.DTOs;

public class LapTimingDto
{
    public int Lap { get; set; }
    public string DriverId { get; set; } = string.Empty;
    public int? Position { get; set; }
    public double? Time { get; set; }
}
