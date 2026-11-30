namespace SlipStream.Feeds.Core.DTOs.Team;

public class TeamTableResponse
{
    public int Season { get; set; }
    public int? AsOfRound { get; set; }
    public List<TeamTableDto> Table { get; set; }
    public HistoryDto History { get; set; }
}