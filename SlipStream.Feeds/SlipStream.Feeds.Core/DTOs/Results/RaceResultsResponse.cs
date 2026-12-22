namespace SlipStream.Feeds.Core.DTOs;

public class RaceResultsResponse
{
    public int Round { get; set; }
    public List<RaceResultDto>? Race { get; set; }
    public List<RaceResultDto>? Sprint { get; set; }
    public List<QualifyingResultDto>? Qualifying { get; set; }
    public double? PoleTime { get; set; }
}
