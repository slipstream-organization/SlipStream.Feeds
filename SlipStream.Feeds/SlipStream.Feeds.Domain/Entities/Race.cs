using SlipStream.Feeds.Domain.Common;

namespace SlipStream.Feeds.Domain.Entities;

public class Race
{
    public Guid Id { get; set; }
    public int Season { get; set; }
    public int Round { get; set; }
    public string Slug { get; set; }
    public string Name { get; set; }
    public string? OfficialName { get; set; }
    public string? Label { get; set; }
    public string CircuitId { get; set; }
    public string Country { get; set; }
    public string City { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsTesting { get; set; }
    public bool IsSprint { get; set; }
    public int? MeetingKey { get; set; }
    public List<RaceSession> Sessions { get; set; }
}