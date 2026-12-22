namespace SlipStream.Feeds.Core.DTOs;

public class RaceReportResponse
{
    public int Round { get; set; }
    public int Laps { get; set; }
    public Dictionary<string, List<int?>> Positions { get; set; } = new();
    public Dictionary<string, List<double?>> LapTimes { get; set; } = new();
    public List<StintDto> Stints { get; set; } = new();
    public List<PitStopDto> PitStops { get; set; } = new();
    public List<NeutralisationDto> Neutralisations { get; set; } = new();
    public List<SpeedTrapDto> SpeedTrap { get; set; } = new();
}
