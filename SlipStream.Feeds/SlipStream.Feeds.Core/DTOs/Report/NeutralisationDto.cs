namespace SlipStream.Feeds.Core.DTOs;

public class NeutralisationDto
{
    public string Kind { get; set; } = string.Empty;
    public int FromLap { get; set; }
    public int ToLap { get; set; }
}
