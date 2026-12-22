using Moq;
using SlipStream.Common;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;
using SlipStream.Feeds.Core.GetRaceResults;
using SlipStream.Feeds.Domain.Common;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Tests.GetRaceResults;

public class GetRaceResultsQueryHandlerTests
{
    private const int Season = 2026;
    private const int Round = 1;

    private readonly Mock<IRaceRepository> _raceRepository = new();
    private readonly Mock<IRaceResultRepository> _raceResultRepository = new();
    private readonly Mock<IDriverRepository> _driverRepository = new();
    private readonly GetRaceResultsQueryHandler _handler;

    private readonly Race _race = new() { Id = Guid.NewGuid(), Season = Season, Round = Round };

    private List<Driver> _drivers = new()
    {
        new() { Id = "russell", Code = "RUS", TeamId = "mercedes" },
        new() { Id = "antonelli", Code = "ANT", TeamId = "mercedes" }
    };

    private List<RaceResult> _raceResults = new();
    private List<QualifyingResult> _qualifyingResults = new();

    public GetRaceResultsQueryHandlerTests()
    {
        _raceRepository.Setup(x => x.GetSeasonEvent(Season, Round, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _race);
        _driverRepository.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => _drivers);
        _raceResultRepository.Setup(x => x.GetRaceResults(_race.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _raceResults);
        _raceResultRepository.Setup(x => x.GetQualifyingResults(_race.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _qualifyingResults);

        _handler = new GetRaceResultsQueryHandler(
            _raceRepository.Object,
            _raceResultRepository.Object,
            _driverRepository.Object);
    }

    private Task<RaceResultsResponse> Run(int round = Round) =>
        _handler.Handle(new GetRaceResultsQuery { Year = Season, Round = round }, CancellationToken.None);

    [Fact]
    public async Task Handle_PoleTimeFromQ3()
    {
        _qualifyingResults = new()
        {
            Qualifying("antonelli", position: 2, q1: "1:19.600", q2: "1:19.000", q3: "1:18.811"),
            Qualifying("russell", position: 1, q1: "1:19.507", q2: "1:18.934", q3: "1:18.518")
        };

        var response = await Run();

        Assert.Equal(78.518, response.PoleTime);
        Assert.Equal("RUS", response.Qualifying![0].DriverCode);
    }

    [Fact]
    public async Task Handle_PoleTimeFallsBackToQ2WithoutQ3()
    {
        _qualifyingResults = new()
        {
            Qualifying("russell", position: 1, q1: "1:19.507", q2: "1:18.934", q3: null)
        };

        var response = await Run();

        Assert.Equal(78.934, response.PoleTime);
    }

    [Fact]
    public async Task Handle_NoQualifying_PoleTimeAndQualifyingAreNull()
    {
        var response = await Run();

        Assert.Null(response.PoleTime);
        Assert.Null(response.Qualifying);
        Assert.Null(response.Race);
        Assert.Null(response.Sprint);
    }

    [Fact]
    public async Task Handle_UnknownRound_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => Run(round: 0));
    }

    private static QualifyingResult Qualifying(string driverId, int position, string? q1, string? q2, string? q3) => new()
    {
        DriverId = driverId,
        TeamId = "mercedes",
        Kind = SessionKind.QUALI,
        Position = position,
        Q1 = q1,
        Q2 = q2,
        Q3 = q3
    };
}
