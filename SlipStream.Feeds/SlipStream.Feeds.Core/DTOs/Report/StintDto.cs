namespace SlipStream.Feeds.Core.DTOs;

public class StintDto
{
    public string DriverCode { get; set; } = string.Empty;
    public string Compound { get; set; } = string.Empty;
    public int FromLap { get; set; }
    public int ToLap { get; set; }
}
