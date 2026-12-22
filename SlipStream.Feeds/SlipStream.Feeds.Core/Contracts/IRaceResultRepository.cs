using SlipStream.Feeds.Domain.Common;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Contracts;

public interface IRaceResultRepository
{
    Task<List<RaceResult>> GetRaceResults(Guid raceId, CancellationToken cancellationToken);
    Task<List<QualifyingResult>> GetQualifyingResults(Guid raceId, CancellationToken cancellationToken);
    Task ReplaceRaceResults(Guid raceId, SessionKind kind, List<RaceResult> results, CancellationToken cancellationToken);
    Task ReplaceQualifyingResults(Guid raceId, SessionKind kind, List<QualifyingResult> results, CancellationToken cancellationToken);
    Task<List<Guid>> GetRaceIdsWithResults(int season, CancellationToken cancellationToken);
    Task<List<RaceResult>> GetFirstResults(int season, SessionKind kind, CancellationToken cancellationToken);
}
