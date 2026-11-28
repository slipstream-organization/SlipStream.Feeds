using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Contracts;

public interface IDriverRepository
{
    Task<List<Driver>> GetAllAsync(CancellationToken cancellationToken);
    Task SaveAsync(List<Driver> drivers, CancellationToken cancellationToken);
}