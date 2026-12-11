namespace SlipStream.Feeds.Core.DTOs.Race;

public class OpenF1MeetingDto
{
    public int MeetingKey { get; set; }
    public string? MeetingName { get; set; }
    public string? MeetingOfficialName { get; set; }
    public string? Location { get; set; }
    public string? CountryCode { get; set; }
    public string? CountryName { get; set; }
    public string? CircuitShortName { get; set; }
    public DateTimeOffset? DateStart { get; set; }
    public DateTimeOffset? DateEnd { get; set; }
}
