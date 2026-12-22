namespace SlipStream.Feeds.Core.DTOs;

public class OpenF1StintDto
{
    public int DriverNumber { get; set; }
    public int? StintNumber { get; set; }
    public int? LapStart { get; set; }
    public int? LapEnd { get; set; }
    public string? Compound { get; set; }
}
