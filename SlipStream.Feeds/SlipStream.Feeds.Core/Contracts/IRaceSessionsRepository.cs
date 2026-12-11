using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Contracts;

public interface IRaceSessionsRepository
{
    Task<List<RaceSession>> GetRaceSessions(CancellationToken cancellationToken);
    Task<RaceSession> GetRaceSessionById(Guid id, CancellationToken cancellationToken);
    Task UpsertRaceSessions(List<RaceSession> raceSessions, CancellationToken cancellationToken);
}