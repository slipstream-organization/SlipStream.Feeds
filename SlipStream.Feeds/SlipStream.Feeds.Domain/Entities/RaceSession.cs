using SlipStream.Feeds.Domain.Common;

namespace SlipStream.Feeds.Domain.Entities;

public class RaceSession
{
    public Guid Id { get; set; }
    public Race Race { get; set; }
    public SessionKind Kind { get; set; }
    public DateTime StartAtUtc { get; set; }
    public DateTime EndAtUtc { get; set; }
    public int? SessionKey { get; set; }
}