using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;
using SlipStream.Feeds.Core.ImportRaceReport;
using SlipStream.Feeds.Domain.Common;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Tests.ImportRaceReport;

public class ImportRaceReportCommandHandlerTests
{
    private const int Season = 2026;
    private const int Round = 1;
    private const int SessionKey = 11234;

    private static readonly DateTimeOffset Start = new(2026, 3, 8, 4, 0, 0, TimeSpan.Zero);

    private readonly Mock<IJolpicaClient> _jolpica = new();
    private readonly Mock<IOpenF1Client> _openF1 = new();
    private readonly Mock<IRaceRepository> _raceRepository = new();
    private readonly Mock<IRaceResultRepository> _raceResultRepository = new();
    private readonly Mock<IRaceReportRepository> _raceReportRepository = new();
    private readonly Mock<IDriverRepository> _driverRepository = new();
    private readonly ImportRaceReportCommandHandler _handler;

    private readonly Race _race;

    private readonly List<Driver> _drivers = new()
    {
        new() { Id = "russell", Code = "RUS", TeamId = "mercedes" },
        new() { Id = "leclerc", Code = "LEC", TeamId = "ferrari" },
        new() { Id = "alonso", Code = "ALO", TeamId = "aston_martin" }
    };

    private List<RaceResult> _results = new();
    private List<LapTimingDto> _timings = new();
    private int _pageSize = 100;
    private List<OpenF1LapDto> _openF1Laps = new();
    private List<OpenF1PitDto> _pits = new();
    private RaceReport? _saved;

    public ImportRaceReportCommandHandlerTests()
    {
        _race = new Race
        {
            Id = Guid.NewGuid(),
            Season = Season,
            Round = Round,
            Sessions = new() { new RaceSession { Kind = SessionKind.RACE, SessionKey = SessionKey } }
        };

        _raceRepository.Setup(x => x.GetSeasonEvent(Season, Round, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _race);
        _raceResultRepository.Setup(x => x.GetRaceResults(_race.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _results);
        _driverRepository.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => _drivers);

        _jolpica.Setup(x => x.GetLaps(Season, Round, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int _, int _, int offset, CancellationToken _) => new LapsPageDto
            {
                Total = _timings.Count,
                Timings = _timings.Skip(offset).Take(_pageSize).ToList()
            });

        _openF1.Setup(x => x.GetDrivers(SessionKey, It.IsAny<CancellationToken>())).ReturnsAsync(new List<DriverOpenF1Dto>
        {
            new() { DriverNumber = 63, NameAcronym = "RUS" },
            new() { DriverNumber = 16, NameAcronym = "LEC" },
            new() { DriverNumber = 14, NameAcronym = "ALO" }
        });
        _openF1.Setup(x => x.GetStints(SessionKey, It.IsAny<CancellationToken>())).ReturnsAsync(new List<OpenF1StintDto>());
        _openF1.Setup(x => x.GetPits(SessionKey, It.IsAny<CancellationToken>())).ReturnsAsync(() => _pits);
        _openF1.Setup(x => x.GetRaceControl(SessionKey, It.IsAny<CancellationToken>())).ReturnsAsync(new List<OpenF1RaceControlDto>());
        _openF1.Setup(x => x.GetLaps(SessionKey, It.IsAny<CancellationToken>())).ReturnsAsync(() => _openF1Laps);

        _raceReportRepository.Setup(x => x.Upsert(It.IsAny<RaceReport>(), It.IsAny<CancellationToken>()))
            .Callback<RaceReport, CancellationToken>((report, _) => _saved = report)
            .Returns(Task.CompletedTask);

        _handler = new ImportRaceReportCommandHandler(
            _jolpica.Object,
            _openF1.Object,
            _raceRepository.Object,
            _raceResultRepository.Object,
            _raceReportRepository.Object,
            _driverRepository.Object,
            NullLogger<ImportRaceReportCommandHandler>.Instance);
    }

    private Task Run() => _handler.Handle(new ImportRaceReportCommand { Season = Season, Round = Round }, CancellationToken.None);

    private RaceReportResponse Saved()
    {
        Assert.NotNull(_saved);
        return JsonSerializer.Deserialize<RaceReportResponse>(_saved!.Data, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }

    private static RaceResult Result(string driverId, int? position, int grid, int laps, Status status = Status.Finished) => new()
    {
        DriverId = driverId,
        Kind = SessionKind.RACE,
        Position = position,
        Grid = grid,
        Laps = laps,
        Status = status
    };

    private void AddLaps(string driverId, params int[] positions)
    {
        for (var i = 0; i < positions.Length; i++)
        {
            _timings.Add(new LapTimingDto { Lap = i + 1, DriverId = driverId, Position = positions[i], Time = 90 + i });
        }
    }

    [Fact]
    public async Task Handle_ReadsLapsPageByPageUntilTotal()
    {
        _results = new() { Result("russell", 1, 1, 3), Result("leclerc", 2, 2, 3) };
        AddLaps("russell", 1, 1, 1);
        AddLaps("leclerc", 2, 2, 2);
        _pageSize = 4;

        await Run();

        _jolpica.Verify(x => x.GetLaps(Season, Round, 0, It.IsAny<CancellationToken>()), Times.Once);
        _jolpica.Verify(x => x.GetLaps(Season, Round, 4, It.IsAny<CancellationToken>()), Times.Once);
        _jolpica.Verify(x => x.GetLaps(Season, Round, It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Exactly(2));

        var report = Saved();
        Assert.Equal(3, report.Laps);
        Assert.Equal(new int?[] { 1, 1, 1, 1 }, report.Positions["RUS"]);
        Assert.Equal(new int?[] { 2, 2, 2, 2 }, report.Positions["LEC"]);
        Assert.Equal(new double?[] { 90, 91, 92 }, report.LapTimes["LEC"]);
    }

    [Fact]
    public async Task Handle_RetiredDriver_PositionsNullAfterLastLap()
    {
        _results = new() { Result("russell", 1, 2, 3), Result("leclerc", null, 1, 1, Status.Dnf) };
        AddLaps("russell", 2, 1, 1);
        AddLaps("leclerc", 1);

        await Run();

        var report = Saved();
        Assert.Equal(new int?[] { 1, 1, null, null }, report.Positions["LEC"]);
        Assert.Equal(new double?[] { 90, null, null }, report.LapTimes["LEC"]);
    }

    [Fact]
    public async Task Handle_LappedDriver_LineEndsOnHisLastLap()
    {
        _results = new()
        {
            Result("russell", 1, 1, 4),
            Result("leclerc", 2, 2, 4),
            Result("alonso", 3, 3, 3)
        };
        AddLaps("russell", 1, 1, 1, 1);
        AddLaps("leclerc", 2, 2, 2, 2);
        AddLaps("alonso", 3, 3, 3);

        await Run();

        var report = Saved();
        Assert.Equal(4, report.Laps);
        Assert.Equal(new int?[] { 3, 3, 3, 3, null }, report.Positions["ALO"]);
    }

    [Fact]
    public async Task Handle_PitLaneStart_PlacedAfterLastGridSlot()
    {
        _results = new()
        {
            Result("russell", 1, 1, 2),
            Result("leclerc", 2, 2, 2),
            Result("alonso", 3, 0, 2)
        };
        AddLaps("russell", 1, 1);
        AddLaps("leclerc", 2, 2);
        AddLaps("alonso", 3, 3);

        await Run();

        var report = Saved();
        Assert.Equal(3, report.Positions["ALO"][0]);
    }

    [Fact]
    public async Task Handle_PitStopFromOutLap_WithDurationsOfMatchingPit()
    {
        _results = new() { Result("russell", 1, 1, 3) };
        AddLaps("russell", 1, 1, 1);
        _openF1Laps = new()
        {
            new() { DriverNumber = 63, LapNumber = 1, StSpeed = 300 },
            new() { DriverNumber = 63, LapNumber = 2, DateStart = Start.AddMinutes(2), StSpeed = 310 },
            new() { DriverNumber = 63, LapNumber = 3, DateStart = Start.AddMinutes(4), IsPitOutLap = true, StSpeed = 250 }
        };
        _pits = new()
        {
            new() { DriverNumber = 63, LapNumber = 46, Date = Start.AddMinutes(4.2), LaneDuration = 18.5, StopDuration = null }
        };

        await Run();

        var report = Saved();
        var stop = Assert.Single(report.PitStops);
        Assert.Equal("RUS", stop.DriverCode);
        Assert.Equal(2, stop.Lap);
        Assert.Equal(18.5, stop.PitLane);
        Assert.Null(stop.Stationary);
        Assert.Equal(310, Assert.Single(report.SpeedTrap).Kmh);
    }

    [Fact]
    public async Task Handle_SourceFails_NothingSaved()
    {
        _results = new() { Result("russell", 1, 1, 3) };
        AddLaps("russell", 1, 1, 1);
        _openF1.Setup(x => x.GetPits(SessionKey, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("OpenF1 is down"));

        await Assert.ThrowsAsync<HttpRequestException>(Run);

        _raceReportRepository.Verify(x => x.Upsert(It.IsAny<RaceReport>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
