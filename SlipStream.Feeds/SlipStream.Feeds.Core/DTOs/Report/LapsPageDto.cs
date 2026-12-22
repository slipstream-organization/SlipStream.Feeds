namespace SlipStream.Feeds.Core.DTOs;

public class LapsPageDto
{
    public int Total { get; set; }
    public List<LapTimingDto> Timings { get; set; } = new();
}
