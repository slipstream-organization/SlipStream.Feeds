namespace SlipStream.Feeds.Core.DTOs.Race;

public class RaceDto
{
    public int Round { get; set; }
    public string RaceName { get; set; }
    public Circuit Circuit { get; set; }
    public List<SessionDto> Sessions { get; set; }
}