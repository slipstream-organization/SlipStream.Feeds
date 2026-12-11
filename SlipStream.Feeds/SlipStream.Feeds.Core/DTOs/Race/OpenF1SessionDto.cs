namespace SlipStream.Feeds.Core.DTOs.Race;

public class OpenF1SessionDto
{
    public int SessionKey { get; set; }
    public string? SessionName { get; set; }
    public int? MeetingKey { get; set; }
    public DateTimeOffset? DateStart { get; set; }
    public DateTimeOffset? DateEnd { get; set; }
}