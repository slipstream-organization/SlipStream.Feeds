namespace SlipStream.Feeds.Core.DTOs;

public class HistoryDto
{
    public List<RoundDto> Rounds { get; set; }
    public Dictionary<string, GraphDto> Series { get; set; }
}