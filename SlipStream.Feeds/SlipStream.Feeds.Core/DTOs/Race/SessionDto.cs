using SlipStream.Feeds.Domain.Common;

namespace SlipStream.Feeds.Core.DTOs.Race;

public class SessionDto
{
    public SessionKind Kind { get; set; }
    public DateTime StartAtUtc { get; set; }
    public DateTime? EndAtUtc { get; set; }
    public string? Status { get; set; }
}