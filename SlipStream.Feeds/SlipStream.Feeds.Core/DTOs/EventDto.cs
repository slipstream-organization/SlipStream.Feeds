using SlipStream.Feeds.Core.DTOs.Race;

namespace SlipStream.Feeds.Core.DTOs;

public class EventDto
{
    public int Season { get; set; }
    public int Round { get; set; }
    public string Slug { get; set; }
    public string OfficialName { get; set; }
    public string Name { get; set; }
    public string Country { get; set; }
    public string? CountryCode { get; set; }
    public string City { get; set; }
    public string CircuitId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int? Laps { get; set; }
    public bool Testing { get; set; }
    public bool Sprint { get; set; }
    public string Status { get; set; }
    public List<SessionDto> Sessions { get; set; }
}