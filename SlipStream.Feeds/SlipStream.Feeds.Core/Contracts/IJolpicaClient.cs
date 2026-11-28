using SlipStream.Feeds.Core.DTOs;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Contracts;

public interface IJolpicaClient
{
    Task<List<Team>> GetTeams(int season, CancellationToken cancellationToken);
    Task<List<Driver>> GetDrivers(int season, string teamId, CancellationToken cancellationToken);
    Task<List<DriverStanding>> GetDriverStandings(int season, int round, CancellationToken cancellationToken);
    Task<List<ConstructorStanding>> GetConstructorStandings(int season, int round, CancellationToken cancellationToken);
    Task<List<DriversOnPositionResponse>> GetDriverOnPosition(int season, int position, CancellationToken cancellationToken);
    Task<int> GetLastRound(int season, CancellationToken cancellationToken);
}