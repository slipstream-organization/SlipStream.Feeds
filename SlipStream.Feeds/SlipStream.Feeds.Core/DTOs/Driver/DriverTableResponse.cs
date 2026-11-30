using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.DTOs;

public class DriverTableResponse
{
    public int Season { get; set; }
    public int? AsOfRound { get; set; }
    public List<DriverTableDto> Table { get; set; }
    public HistoryDto History { get; set; }
}