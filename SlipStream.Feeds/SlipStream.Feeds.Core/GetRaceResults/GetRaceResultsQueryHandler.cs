using System.Globalization;
using MediatR;
using SlipStream.Common;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;
using SlipStream.Feeds.Domain.Common;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.GetRaceResults;

public class GetRaceResultsQuery : IRequest<RaceResultsResponse>
{
    public int Year { get; set; }
    public int Round { get; set; }
}

public class GetRaceResultsQueryHandler : IRequestHandler<GetRaceResultsQuery, RaceResultsResponse>
{
    private readonly IRaceRepository _raceRepository;
    private readonly IRaceResultRepository _raceResultRepository;
    private readonly IDriverRepository _driverRepository;

    public GetRaceResultsQueryHandler(
        IRaceRepository raceRepository,
        IRaceResultRepository raceResultRepository,
        IDriverRepository driverRepository)
    {
        _raceRepository = raceRepository;
        _raceResultRepository = raceResultRepository;
        _driverRepository = driverRepository;
    }

    public async Task<RaceResultsResponse> Handle(GetRaceResultsQuery request, CancellationToken cancellationToken)
    {
        var race = request.Round > 0
            ? await _raceRepository.GetSeasonEvent(request.Year, request.Round, cancellationToken)
            : null;

        if (race is null || race.IsTesting)
        {
            throw new NotFoundException($"Event {request.Year}/{request.Round} not found");
        }

        var codes = new Dictionary<string, string>();
        foreach (var driver in await _driverRepository.GetAllAsync(cancellationToken))
        {
            codes[driver.Id] = driver.Code;
        }

        var raceResults = await _raceResultRepository.GetRaceResults(race.Id, cancellationToken);
        var qualifyingResults = await _raceResultRepository.GetQualifyingResults(race.Id, cancellationToken);

        var qualifying = new List<QualifyingResultDto>();
        foreach (var result in qualifyingResults.OrderBy(r => r.Position))
        {
            qualifying.Add(new QualifyingResultDto
            {
                Position = result.Position,
                DriverCode = codes.GetValueOrDefault(result.DriverId, result.DriverId),
                TeamId = result.TeamId,
                Q1 = result.Q1,
                Q2 = result.Q2,
                Q3 = result.Q3
            });
        }

        return new RaceResultsResponse
        {
            Round = race.Round,
            Race = BuildRaceResults(raceResults, SessionKind.RACE, codes),
            Sprint = BuildRaceResults(raceResults, SessionKind.SPRINT, codes),
            Qualifying = qualifying.Count > 0 ? qualifying : null,
            PoleTime = GetPoleTime(qualifyingResults)
        };
    }

    private static List<RaceResultDto>? BuildRaceResults(
        List<RaceResult> results,
        SessionKind kind,
        Dictionary<string, string> codes)
    {
        var sorted = results
            .Where(r => r.Kind == kind)
            .OrderBy(r => r.Position is null)
            .ThenBy(r => r.Position)
            .ThenByDescending(r => r.Laps)
            .ToList();

        if (sorted.Count == 0)
        {
            return null;
        }

        var rows = new List<RaceResultDto>();

        foreach (var result in sorted)
        {
            rows.Add(new RaceResultDto
            {
                Position = result.Position,
                DriverCode = codes.GetValueOrDefault(result.DriverId, result.DriverId),
                TeamId = result.TeamId,
                Grid = result.Grid,
                Laps = result.Laps,
                Time = result.Time,
                Points = result.Points,
                FastestLap = result.FastestLap,
                Status = result.Status.ToString().ToLowerInvariant()
            });
        }

        return rows;
    }

    private static double? GetPoleTime(List<QualifyingResult> results)
    {
        var pole = results.FirstOrDefault(r => r.Position == 1);
        if (pole is null)
        {
            return null;
        }

        return ParseLapTime(pole.Q3) ?? ParseLapTime(pole.Q2) ?? ParseLapTime(pole.Q1);
    }

    private static double? ParseLapTime(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var parts = value.Split(':');
        if (parts.Length > 2)
        {
            return null;
        }

        var minutes = 0;
        if (parts.Length == 2 && !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out minutes))
        {
            return null;
        }

        if (!double.TryParse(parts[^1], NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds))
        {
            return null;
        }

        return Math.Round(minutes * 60 + seconds, 3);
    }
}
