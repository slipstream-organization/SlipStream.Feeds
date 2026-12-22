using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Contracts;

public interface IRaceRepository
{
    Task<List<Race>> GetRaces(CancellationToken cancellationToken);
    Task<Race> GetRaceById(Guid id, CancellationToken cancellationToken);
    Task<Race> GetRaceByRound(int season, int round, CancellationToken cancellationToken);
    Task UpsertRaces(List<Race> races, CancellationToken cancellationToken);
    Task<List<Race>> GetSeasonEvents(int season, CancellationToken cancellationToken);
    Task<Race?> GetSeasonEvent(int season, int round, CancellationToken cancellationToken);
    Task<List<Race>> GetEventsEndingFrom(DateOnly fromDate, int take, CancellationToken cancellationToken);
    Task<List<Race>> GetEventsStartingUntil(DateOnly toDate, int take, CancellationToken cancellationToken);
}