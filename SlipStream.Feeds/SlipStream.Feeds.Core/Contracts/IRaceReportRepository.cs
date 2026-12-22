using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Contracts;

public interface IRaceReportRepository
{
    Task<RaceReport?> GetRaceReport(Guid raceId, CancellationToken cancellationToken);
    Task<List<Guid>> GetRaceIdsWithReports(int season, CancellationToken cancellationToken);
    Task Upsert(RaceReport report, CancellationToken cancellationToken);
}
