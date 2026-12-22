using MediatR;
using Microsoft.Extensions.Logging;
using SlipStream.Common;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Domain.Common;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.ImportRaceResults;

public class ImportRaceResultsCommand : IRequest
{
    public int Season { get; set; }
    public int Round { get; set; }
}

public class ImportRaceResultsCommandHandler : IRequestHandler<ImportRaceResultsCommand>
{
    private const int RacePointsPositions = 10;
    private const int SprintPointsPositions = 8;
    private const int FirstFastestLapPointSeason = 2019;
    private const int LastFastestLapPointSeason = 2024;

    private readonly IJolpicaClient _jolpicaClient;
    private readonly IRaceRepository _raceRepository;
    private readonly IRaceResultRepository _raceResultRepository;
    private readonly ISeasonRepository _seasonRepository;
    private readonly IDriverRepository _driverRepository;
    private readonly ITeamRepository _teamRepository;
    private readonly ILogger<ImportRaceResultsCommandHandler> _logger;

    public ImportRaceResultsCommandHandler(
        IJolpicaClient jolpicaClient,
        IRaceRepository raceRepository,
        IRaceResultRepository raceResultRepository,
        ISeasonRepository seasonRepository,
        IDriverRepository driverRepository,
        ITeamRepository teamRepository,
        ILogger<ImportRaceResultsCommandHandler> logger)
    {
        _jolpicaClient = jolpicaClient;
        _raceRepository = raceRepository;
        _raceResultRepository = raceResultRepository;
        _seasonRepository = seasonRepository;
        _driverRepository = driverRepository;
        _teamRepository = teamRepository;
        _logger = logger;
    }

    public async Task Handle(ImportRaceResultsCommand request, CancellationToken cancellationToken)
    {
        var race = request.Round > 0
            ? await _raceRepository.GetSeasonEvent(request.Season, request.Round, cancellationToken)
            : null;

        if (race is null || race.IsTesting)
        {
            throw new NotFoundException($"Event {request.Season}/{request.Round} not found");
        }

        var driverIds = new HashSet<string>();
        foreach (var driver in await _driverRepository.GetAllAsync(cancellationToken))
        {
            driverIds.Add(driver.Id);
        }

        var teamIds = new HashSet<string>();
        foreach (var team in await _teamRepository.GetTeamsAsync(cancellationToken))
        {
            teamIds.Add(team.Id);
        }

        var raceResults = await _jolpicaClient.GetRaceResults(request.Season, request.Round, cancellationToken);
        await SaveRaceResults(race, SessionKind.RACE, raceResults, driverIds, teamIds, cancellationToken);

        if (race.IsSprint)
        {
            var sprintResults = await _jolpicaClient.GetSprintResults(request.Season, request.Round, cancellationToken);
            await SaveRaceResults(race, SessionKind.SPRINT, sprintResults, driverIds, teamIds, cancellationToken);
        }

        var qualifyingResults = await _jolpicaClient.GetQualifyingResults(request.Season, request.Round, cancellationToken);
        await SaveQualifyingResults(race, qualifyingResults, driverIds, teamIds, cancellationToken);

        await UpdateSeason(request.Season, cancellationToken);
    }

    private async Task SaveRaceResults(
        Race race,
        SessionKind kind,
        List<RaceResult> results,
        HashSet<string> driverIds,
        HashSet<string> teamIds,
        CancellationToken cancellationToken)
    {
        if (results.Count == 0)
        {
            _logger.LogInformation("No {Kind} results for {Season}/{Round} in Jolpica, existing rows kept",
                kind, race.Season, race.Round);
            return;
        }

        var rows = new List<RaceResult>();

        foreach (var result in results)
        {
            if (!driverIds.Contains(result.DriverId) || !teamIds.Contains(result.TeamId))
            {
                _logger.LogWarning("Skipped {Kind} result {Season}/{Round}: unknown driver {DriverId} or team {TeamId}",
                    kind, race.Season, race.Round, result.DriverId, result.TeamId);
                continue;
            }

            result.Id = Guid.NewGuid();
            result.RaceId = race.Id;
            result.Kind = kind;
            rows.Add(result);
        }

        await _raceResultRepository.ReplaceRaceResults(race.Id, kind, rows, cancellationToken);

        _logger.LogInformation("{Kind} results {Season}/{Round} imported: {Count} rows",
            kind, race.Season, race.Round, rows.Count);
    }

    private async Task SaveQualifyingResults(
        Race race,
        List<QualifyingResult> results,
        HashSet<string> driverIds,
        HashSet<string> teamIds,
        CancellationToken cancellationToken)
    {
        if (results.Count == 0)
        {
            _logger.LogInformation("No {Kind} results for {Season}/{Round} in Jolpica, existing rows kept",
                SessionKind.QUALI, race.Season, race.Round);
            return;
        }

        var rows = new List<QualifyingResult>();

        foreach (var result in results)
        {
            if (!driverIds.Contains(result.DriverId) || !teamIds.Contains(result.TeamId))
            {
                _logger.LogWarning("Skipped {Kind} result {Season}/{Round}: unknown driver {DriverId} or team {TeamId}",
                    SessionKind.QUALI, race.Season, race.Round, result.DriverId, result.TeamId);
                continue;
            }

            result.Id = Guid.NewGuid();
            result.RaceId = race.Id;
            result.Kind = SessionKind.QUALI;
            rows.Add(result);
        }

        await _raceResultRepository.ReplaceQualifyingResults(race.Id, SessionKind.QUALI, rows, cancellationToken);

        _logger.LogInformation("{Kind} results {Season}/{Round} imported: {Count} rows",
            SessionKind.QUALI, race.Season, race.Round, rows.Count);
    }

    private async Task UpdateSeason(int year, CancellationToken cancellationToken)
    {
        var events = await _raceRepository.GetSeasonEvents(year, cancellationToken);
        var rounds = events.Count(r => !r.IsTesting);

        var firstRace = await _raceResultRepository.GetFirstResults(year, SessionKind.RACE, cancellationToken);
        var firstSprint = await _raceResultRepository.GetFirstResults(year, SessionKind.SPRINT, cancellationToken);

        var hasFastestLapPoint = year >= FirstFastestLapPointSeason && year <= LastFastestLapPointSeason;

        await _seasonRepository.Upsert(new Season
        {
            Year = year,
            Rounds = rounds,
            RacePoints = TopPoints(firstRace, RacePointsPositions, hasFastestLapPoint),
            SprintPoints = TopPoints(firstSprint, SprintPointsPositions, false)
        }, cancellationToken);
    }

    private static int[] TopPoints(List<RaceResult> results, int positions, bool hasFastestLapPoint)
    {
        var points = new List<int>();

        foreach (var result in results.Where(r => r.Position is not null).OrderBy(r => r.Position))
        {
            if (points.Count == positions)
            {
                break;
            }

            var value = (int)Math.Round(result.Points);
            if (hasFastestLapPoint && result.FastestLap && value > 0)
            {
                value -= 1;
            }

            points.Add(value);
        }

        return points.ToArray();
    }
}
