namespace SlipStream.Feeds.Core.DTOs.Race;

public class EventDto
{
    public int Season { get; set; }
    public int Round { get; set; }
    public string Slug { get; set; }
    public string OfficialName { get; set; }
    public string Country { get; set; }
    public string CountryCode { get; set; }
    public string CircuitiId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int Laps { get; set; }
    public bool Testing { get; set; }
    public string Status { get; set; }
    public SessionDto Sessions { get; set; }
}