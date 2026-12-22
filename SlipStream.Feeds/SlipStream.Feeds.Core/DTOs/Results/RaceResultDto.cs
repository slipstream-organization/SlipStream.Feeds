namespace SlipStream.Feeds.Core.DTOs;

public class RaceResultDto
{
    public int? Position { get; set; }
    public string DriverCode { get; set; } = string.Empty;
    public string TeamId { get; set; } = string.Empty;
    public int Grid { get; set; }
    public int Laps { get; set; }
    public string Time { get; set; } = string.Empty;
    public decimal Points { get; set; }
    public bool FastestLap { get; set; }
    public string Status { get; set; } = string.Empty;
}
