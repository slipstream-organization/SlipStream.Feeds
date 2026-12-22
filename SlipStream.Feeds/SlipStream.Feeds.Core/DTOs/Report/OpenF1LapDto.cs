namespace SlipStream.Feeds.Core.DTOs;

public class OpenF1LapDto
{
    public int DriverNumber { get; set; }
    public int LapNumber { get; set; }
    public DateTimeOffset? DateStart { get; set; }
    public bool? IsPitOutLap { get; set; }
    public int? StSpeed { get; set; }
}
