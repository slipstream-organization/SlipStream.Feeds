using System.Collections.ObjectModel;
using MediatR;
using Microsoft.Extensions.Logging;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.ImportStandings;

public class ImportStandingsCommand : IRequest
{
    public int Season { get; set; }
}

public class ImportStandingsCommandHandler : IRequestHandler<ImportStandingsCommand>
{
    private readonly IJolpicaClient _jolpica;
    private readonly IOpenF1Client _openF1Client;
    private readonly ILogger<ImportStandingsCommandHandler> _logger;
    private readonly IStandingRepository _standingRepository;
    private readonly IDriverRepository _driverRepository;
    private readonly ITeamRepository _teamRepository;

    public ImportStandingsCommandHandler(
        IJolpicaClient jolpica, 
        IOpenF1Client openF1Client,
        ILogger<ImportStandingsCommandHandler> logger,
        IStandingRepository standingRepository,
        IDriverRepository driverRepository,
        ITeamRepository teamRepository)
    {
        _jolpica = jolpica;
        _openF1Client = openF1Client;
        _logger = logger;
        _standingRepository = standingRepository;
        _driverRepository = driverRepository;
        _teamRepository = teamRepository;
    }
    public async Task Handle(ImportStandingsCommand request, CancellationToken cancellationToken)
    {
        var round = await _jolpica.GetLastRound(request.Season, cancellationToken);
        var sessions = await _openF1Client.GetSessions(request.Season, cancellationToken);
        int lastSessionKey = sessions.Select(s => s.SessionKey).LastOrDefault();
        var rawDrivers = await _openF1Client.GetDrivers(lastSessionKey, cancellationToken);
        
        var teams = await _jolpica.GetTeams(request.Season, cancellationToken);
        var drivers = new List<Driver>();

        foreach (var team in teams)
        {
            var teamDrivers = await _jolpica.GetDrivers(request.Season, team.Id, cancellationToken);
            foreach (var driver in teamDrivers)
            {
                var tempDriver = rawDrivers.FirstOrDefault(d => d.DriverNumber == driver.Number);
                driver.Headshot = tempDriver?.HeadshotUrl;
            }
            drivers.AddRange(teamDrivers);
        }
        
        drivers = drivers
            .GroupBy(d => d.Id)
            .Select(g => g.Last())
            .ToList();

        var previousDriversStandings = await _standingRepository.GetDriveStandingAsync(request.Season, cancellationToken);
        var previousConstructorsStandings = await _standingRepository.GetConstructorStandingAsync(request.Season, cancellationToken);

        var currentDriverStanding = await _jolpica.GetDriverStandings(request.Season, round, cancellationToken);
        var currentConstructorStanding = await _jolpica.GetConstructorStandings(request.Season, round, cancellationToken);
        
        previousDriversStandings.AddRange(currentDriverStanding);
        previousConstructorsStandings.AddRange(currentConstructorStanding);

        await CalculatePodiums(request.Season, round, currentDriverStanding, currentConstructorStanding, cancellationToken);
        
        await _teamRepository.SaveChanges(teams, cancellationToken);
        await _driverRepository.SaveAsync(drivers, cancellationToken);
        await _standingRepository.AddRoundAsync(
            request.Season, 
            currentDriverStanding, 
            currentConstructorStanding,
            cancellationToken);
        
        _logger.LogInformation("All teams, drivers and standings saved");
    }

    private async Task CalculatePodiums(
        int season,
        int lastRound,
        List<DriverStanding> driverStandings,
        List<ConstructorStanding> constructorStandings,
        CancellationToken cancellationToken)
    {
        var podiums = new List<DriversOnPositionResponse>();

        for (int position = 1; position <= 3; position++)
        {
            var results = await _jolpica.GetDriverOnPosition(season, position, cancellationToken);
            podiums.AddRange(results);
        }

        var driverPodiums = new Dictionary<string, int>();
        var teamPodiums = new Dictionary<string, int>();

        for (int round = 1; round <= lastRound; round++)
        {
            foreach (var podium in podiums.Where(p => p.Round == round))
            {
                driverPodiums[podium.DriverId] = driverPodiums.GetValueOrDefault(podium.DriverId) + 1;
                teamPodiums[podium.TeamId] = teamPodiums.GetValueOrDefault(podium.TeamId) + 1;
            }

            foreach (var standing in driverStandings.Where(s => s.Round == round))
            {
                standing.Podiums = driverPodiums.GetValueOrDefault(standing.DriverId);
            }

            foreach (var standing in constructorStandings.Where(s => s.Round == round))
            {
                standing.Podiums = teamPodiums.GetValueOrDefault(standing.TeamId);
            }
        }
    }
}