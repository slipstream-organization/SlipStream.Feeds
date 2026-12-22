using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using SlipStream.Common;
using SlipStream.Feeds.Core.Common;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;
using SlipStream.Feeds.Domain.Common;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.ImportRaceReport;

public class ImportRaceReportCommand : IRequest
{
    public int Season { get; set; }
    public int Round { get; set; }
}

public class ImportRaceReportCommandHandler : IRequestHandler<ImportRaceReportCommand>
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IJolpicaClient _jolpicaClient;
    private readonly IOpenF1Client _openF1Client;
    private readonly IRaceRepository _raceRepository;
    private readonly IRaceResultRepository _raceResultRepository;
    private readonly IRaceReportRepository _raceReportRepository;
    private readonly IDriverRepository _driverRepository;
    private readonly ILogger<ImportRaceReportCommandHandler> _logger;

    public ImportRaceReportCommandHandler(
        IJolpicaClient jolpicaClient,
        IOpenF1Client openF1Client,
        IRaceRepository raceRepository,
        IRaceResultRepository raceResultRepository,
        IRaceReportRepository raceReportRepository,
        IDriverRepository driverRepository,
        ILogger<ImportRaceReportCommandHandler> logger)
    {
        _jolpicaClient = jolpicaClient;
        _openF1Client = openF1Client;
        _raceRepository = raceRepository;
        _raceResultRepository = raceResultRepository;
        _raceReportRepository = raceReportRepository;
        _driverRepository = driverRepository;
        _logger = logger;
    }

    public async Task Handle(ImportRaceReportCommand request, CancellationToken cancellationToken)
    {
        var race = request.Round > 0
            ? await _raceRepository.GetSeasonEvent(request.Season, request.Round, cancellationToken)
            : null;

        if (race is null || race.IsTesting)
        {
            throw new NotFoundException($"Event {request.Season}/{request.Round} not found");
        }

        var session = race.Sessions?.FirstOrDefault(s => s.Kind == SessionKind.RACE);
        if (session?.SessionKey is null)
        {
            _logger.LogWarning("No OpenF1 session key for race {Season}/{Round}, report skipped", request.Season, request.Round);
            return;
        }

        var results = new List<RaceResult>();
        foreach (var result in await _raceResultRepository.GetRaceResults(race.Id, cancellationToken))
        {
            if (result.Kind == SessionKind.RACE)
            {
                results.Add(result);
            }
        }

        if (results.Count == 0)
        {
            _logger.LogWarning("No race results for {Season}/{Round}, report skipped", request.Season, request.Round);
            return;
        }

        var codes = new Dictionary<string, string>();
        foreach (var driver in await _driverRepository.GetAllAsync(cancellationToken))
        {
            codes[driver.Id] = driver.Code;
        }

        var sessionKey = session.SessionKey.Value;
        var timings = await GetLapTimings(request.Season, request.Round, cancellationToken);
        var openF1Drivers = await _openF1Client.GetDrivers(sessionKey, cancellationToken);
        var stints = await _openF1Client.GetStints(sessionKey, cancellationToken);
        var pits = await _openF1Client.GetPits(sessionKey, cancellationToken);
        var raceControl = await _openF1Client.GetRaceControl(sessionKey, cancellationToken);
        var openF1Laps = await _openF1Client.GetLaps(sessionKey, cancellationToken);

        var laps = 0;
        foreach (var timing in timings)
        {
            laps = Math.Max(laps, timing.Lap);
        }

        if (laps == 0)
        {
            _logger.LogWarning("No laps for {Season}/{Round} in Jolpica, report skipped", request.Season, request.Round);
            return;
        }

        var numbers = new Dictionary<int, string>();
        foreach (var driver in openF1Drivers)
        {
            if (!string.IsNullOrWhiteSpace(driver.NameAcronym))
            {
                numbers[driver.DriverNumber] = driver.NameAcronym;
            }
        }

        var report = new RaceReportResponse
        {
            Round = race.Round,
            Laps = laps
        };

        BuildPositions(report, results, timings, codes);
        report.Stints = BuildStints(stints, numbers);
        report.PitStops = BuildPitStops(openF1Laps, pits, numbers);
        report.Neutralisations = NeutralisationCalculator.Calculate(raceControl, laps);
        report.SpeedTrap = BuildSpeedTrap(openF1Laps, numbers);

        await _raceReportRepository.Upsert(new RaceReport
        {
            RaceId = race.Id,
            Laps = laps,
            Data = JsonSerializer.Serialize(report, _jsonOptions),
            UpdatedAt = DateTime.UtcNow
        }, cancellationToken);

        _logger.LogInformation("Race report {Season}/{Round} imported: {Laps} laps, {PitStops} pit stops, {Periods} neutralisations",
            request.Season, request.Round, laps, report.PitStops.Count, report.Neutralisations.Count);
    }

    private async Task<List<LapTimingDto>> GetLapTimings(int season, int round, CancellationToken cancellationToken)
    {
        var timings = new List<LapTimingDto>();
        int total;

        do
        {
            var page = await _jolpicaClient.GetLaps(season, round, timings.Count, cancellationToken);
            total = page.Total;

            if (page.Timings.Count == 0)
            {
                break;
            }

            timings.AddRange(page.Timings);
        }
        while (timings.Count < total);

        return timings;
    }

    private void BuildPositions(
        RaceReportResponse report,
        List<RaceResult> results,
        List<LapTimingDto> timings,
        Dictionary<string, string> codes)
    {
        var lastGrid = 0;
        foreach (var result in results)
        {
            lastGrid = Math.Max(lastGrid, result.Grid);
        }

        var sorted = results
            .OrderBy(r => r.Position is null)
            .ThenBy(r => r.Position)
            .ThenByDescending(r => r.Laps)
            .ToList();

        foreach (var result in sorted)
        {
            if (!codes.TryGetValue(result.DriverId, out var code))
            {
                _logger.LogWarning("Skipped driver {DriverId} in report {Round}: not in database", result.DriverId, report.Round);
                continue;
            }

            AddDriver(report, code);
            report.Positions[code][0] = result.Grid > 0 ? result.Grid : ++lastGrid;
        }

        var unknown = new HashSet<string>();
        foreach (var timing in timings)
        {
            if (!codes.TryGetValue(timing.DriverId, out var code))
            {
                unknown.Add(timing.DriverId);
                continue;
            }

            AddDriver(report, code);
            report.Positions[code][timing.Lap] = timing.Position;
            report.LapTimes[code][timing.Lap - 1] = timing.Time;
        }

        foreach (var driverId in unknown)
        {
            _logger.LogWarning("Skipped laps of driver {DriverId} in report {Round}: not in database", driverId, report.Round);
        }
    }

    private static void AddDriver(RaceReportResponse report, string code)
    {
        if (report.Positions.ContainsKey(code))
        {
            return;
        }

        report.Positions[code] = Enumerable.Repeat<int?>(null, report.Laps + 1).ToList();
        report.LapTimes[code] = Enumerable.Repeat<double?>(null, report.Laps).ToList();
    }

    private List<StintDto> BuildStints(List<OpenF1StintDto> stints, Dictionary<int, string> numbers)
    {
        var rows = new List<StintDto>();
        var unknown = new HashSet<int>();

        foreach (var stint in stints.OrderBy(s => s.DriverNumber).ThenBy(s => s.LapStart))
        {
            if (!numbers.TryGetValue(stint.DriverNumber, out var code))
            {
                unknown.Add(stint.DriverNumber);
                continue;
            }

            if (stint.LapStart is null || stint.LapEnd is null || string.IsNullOrWhiteSpace(stint.Compound))
            {
                continue;
            }

            rows.Add(new StintDto
            {
                DriverCode = code,
                Compound = stint.Compound,
                FromLap = stint.LapStart.Value,
                ToLap = stint.LapEnd.Value
            });
        }

        LogUnknownNumbers(unknown, "stints");
        return rows;
    }

    private List<PitStopDto> BuildPitStops(List<OpenF1LapDto> laps, List<OpenF1PitDto> pits, Dictionary<int, string> numbers)
    {
        var rows = new List<PitStopDto>();
        var unknown = new HashSet<int>();

        foreach (var driverLaps in laps.GroupBy(l => l.DriverNumber))
        {
            if (!numbers.TryGetValue(driverLaps.Key, out var code))
            {
                unknown.Add(driverLaps.Key);
                continue;
            }

            var ordered = driverLaps.OrderBy(l => l.LapNumber).ToList();
            for (var i = 0; i < ordered.Count; i++)
            {
                var outLap = ordered[i];
                if (outLap.IsPitOutLap != true || outLap.LapNumber <= 1)
                {
                    continue;
                }

                var nextStart = i + 1 < ordered.Count ? ordered[i + 1].DateStart : null;
                var pit = FindPit(pits, driverLaps.Key, outLap.DateStart, nextStart);

                rows.Add(new PitStopDto
                {
                    DriverCode = code,
                    Lap = outLap.LapNumber - 1,
                    PitLane = pit?.LaneDuration ?? pit?.PitDuration,
                    Stationary = pit?.StopDuration
                });
            }
        }

        LogUnknownNumbers(unknown, "laps");
        return rows.OrderBy(p => p.Lap).ThenBy(p => p.DriverCode).ToList();
    }

    private static OpenF1PitDto? FindPit(List<OpenF1PitDto> pits, int driverNumber, DateTimeOffset? from, DateTimeOffset? to)
    {
        if (from is null)
        {
            return null;
        }

        foreach (var pit in pits)
        {
            if (pit.DriverNumber != driverNumber || pit.Date is null)
            {
                continue;
            }

            if (pit.Date >= from && (to is null || pit.Date < to))
            {
                return pit;
            }
        }

        return null;
    }

    private List<SpeedTrapDto> BuildSpeedTrap(List<OpenF1LapDto> laps, Dictionary<int, string> numbers)
    {
        var best = new Dictionary<string, int>();

        foreach (var lap in laps)
        {
            if (lap.StSpeed is null || !numbers.TryGetValue(lap.DriverNumber, out var code))
            {
                continue;
            }

            if (!best.TryGetValue(code, out var speed) || lap.StSpeed.Value > speed)
            {
                best[code] = lap.StSpeed.Value;
            }
        }

        var rows = new List<SpeedTrapDto>();
        foreach (var item in best.OrderByDescending(b => b.Value))
        {
            rows.Add(new SpeedTrapDto
            {
                DriverCode = item.Key,
                Kmh = item.Value
            });
        }

        return rows;
    }

    private void LogUnknownNumbers(HashSet<int> numbers, string source)
    {
        foreach (var number in numbers)
        {
            _logger.LogWarning("Skipped OpenF1 {Source} of car {Number}: not in session drivers", source, number);
        }
    }
}
