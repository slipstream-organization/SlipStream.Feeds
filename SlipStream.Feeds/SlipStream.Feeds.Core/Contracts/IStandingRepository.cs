using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Contracts;

public interface IStandingRepository
{
    Task<List<DriverStanding>> GetDriveStandingAsync(int season, CancellationToken cancellationToken);
    Task<List<ConstructorStanding>> GetConstructorStandingAsync(int season, CancellationToken cancellationToken);

    Task ReplaceSeasonAsync(
        int season, 
        List<DriverStanding> driverStandings, 
        List<ConstructorStanding> constructorStandings,
        CancellationToken cancellationToken
        );
}