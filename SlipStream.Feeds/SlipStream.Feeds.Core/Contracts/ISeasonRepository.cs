using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Contracts;

public interface ISeasonRepository
{
    Task<Season?> GetLatest(CancellationToken cancellationToken);
    Task Upsert(Season season, CancellationToken cancellationToken);
}
