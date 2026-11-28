using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Contracts;

public interface ITeamRepository
{
    Task<List<Team>> GetTeamsAsync(CancellationToken cancellationToken);
    Task SaveChanges(List<Team> teams, CancellationToken cancellationToken);
}