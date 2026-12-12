using Moq;
using SlipStream.Common;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.GetDriverStandings;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Tests.GetDriverStandings;

public class GetDriverStandingsQueryHandlerTests
{
    private const int Season = 2026;

    private readonly Mock<IDriverRepository> _driverRepository = new();
    private readonly Mock<IStandingRepository> _standingRepository = new();
    private readonly Mock<ITeamRepository> _teamRepository = new();
    private readonly Mock<IRaceRepository> _raceRepository = new();
    private readonly GetDriverStandingsQueryHandler _handler;

    private List<Driver> _drivers = new()
    {
        new() { Id = "norris", Code = "NOR", Name = "Lando", Surname = "Norris", TeamId = "mclaren" },
        new() { Id = "piastri", Code = "PIA", Name = "Oscar", Surname = "Piastri", TeamId = "mclaren" },
        new() { Id = "leclerc", Code = "LEC", Name = "Charles", Surname = "Leclerc", TeamId = "ferrari" }
    };

    private List<Team> _teams = new()
    {
        new() { Id = "mclaren", Name = "McLaren" },
        new() { Id = "ferrari", Name = "Ferrari" }
    };

    private List<DriverStanding> _standings = new()
    {
        Standing("norris", round: 1, position: 2, points: 18, wins: 0, podiums: 1),
        Standing("piastri", round: 1, position: 1, points: 25, wins: 1, podiums: 1),
        Standing("leclerc", round: 1, position: 3, points: 15, wins: 0, podiums: 1),
        Standing("norris", round: 2, position: 1, points: 43, wins: 1, podiums: 2),
        Standing("piastri", round: 2, position: 3, points: 37, wins: 1, podiums: 1),
        Standing("leclerc", round: 2, position: 2, points: 40, wins: 1, podiums: 2)
    };

    public GetDriverStandingsQueryHandlerTests()
    {
        _driverRepository.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => _drivers);
        _teamRepository.Setup(x => x.GetTeamsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => _teams);
        _standingRepository.Setup(x => x.GetDriveStandingAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _standings);

        _handler = new GetDriverStandingsQueryHandler(
            _driverRepository.Object,
            _standingRepository.Object,
            _teamRepository.Object,
            _raceRepository.Object);
    }

    private Task<DTOs.DriverTableResponse> Run() =>
        _handler.Handle(new GetDriverStandingsQuery { Season = Season }, CancellationToken.None);

    [Fact]
    public async Task Handle_RequestsStandingsForSeason()
    {
        await Run();

        _standingRepository.Verify(x => x.GetDriveStandingAsync(Season, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NoStandings_ThrowsNotFound()
    {
        _standings = new();

        await Assert.ThrowsAsync<NotFoundException>(Run);
    }

    [Fact]
    public async Task Handle_ReturnsSeasonAndLastRound()
    {
        var result = await Run();

        Assert.Equal(Season, result.Season);
        Assert.Equal(2, result.AsOfRound);
    }

    [Fact]
    public async Task Handle_TableContainsOnlyLastRound_OrderedByPosition()
    {
        var result = await Run();

        Assert.Equal(new[] { "NOR", "LEC", "PIA" }, result.Table.Select(r => r.Id));
        Assert.Equal(new[] { 1, 2, 3 }, result.Table.Select(r => r.Position));
    }

    [Fact]
    public async Task Handle_MapsDriverRow()
    {
        var result = await Run();

        var row = result.Table.First();
        Assert.Equal("NOR", row.Id);
        Assert.Equal("Lando Norris", row.Name);
        Assert.Equal("mclaren", row.TeamId);
        Assert.Equal("McLaren", row.TeamName);
        Assert.Equal(43, row.Points);
        Assert.Equal(1, row.Wins);
        Assert.Equal(2, row.Podiums);
    }

    [Fact]
    public async Task Handle_UnknownTeam_TeamNameIsNull()
    {
        _teams = new();

        var result = await Run();

        Assert.All(result.Table, r => Assert.Null(r.TeamName));
    }

    [Fact]
    public async Task Handle_HistoryHasSortedRounds()
    {
        _standings.Reverse();

        var result = await Run();

        Assert.Equal(new[] { 1, 2 }, result.History.Rounds.Select(r => r.Round));
        Assert.Equal(new[] { "R1", "R2" }, result.History.Rounds.Select(r => r.Label));
    }

    [Fact]
    public async Task Handle_HistorySeriesKeyedByDriverCode()
    {
        var result = await Run();

        Assert.Equal(new[] { "LEC", "NOR", "PIA" }, result.History.Series.Keys.OrderBy(k => k));
        Assert.Equal(new double?[] { 18, 43 }, result.History.Series["NOR"].Points);
        Assert.Equal(new int?[] { 2, 1 }, result.History.Series["NOR"].Positions);
    }

    [Fact]
    public async Task Handle_DriverMissingInRound_HasNullInHistory()
    {
        _drivers.Add(new() { Id = "hamilton", Code = "HAM", Name = "Lewis", Surname = "Hamilton", TeamId = "ferrari" });
        _standings.Add(Standing("hamilton", round: 2, position: 4, points: 12, wins: 0, podiums: 0));

        var result = await Run();

        Assert.Equal(new double?[] { null, 12 }, result.History.Series["HAM"].Points);
        Assert.Equal(new int?[] { null, 4 }, result.History.Series["HAM"].Positions);
    }

    [Fact]
    public async Task Handle_DriverWithoutStandings_IsNotInHistory()
    {
        _drivers.Add(new() { Id = "reserve", Code = "RES", Name = "Reserve", Surname = "Driver", TeamId = "ferrari" });

        var result = await Run();

        Assert.False(result.History.Series.ContainsKey("RES"));
        Assert.DoesNotContain(result.Table, r => r.Id == "RES");
    }

    private static DriverStanding Standing(string driverId, int round, int position, double points, int wins, int podiums) => new()
    {
        Season = Season,
        DriverId = driverId,
        Round = round,
        Position = position,
        Points = points,
        Wins = wins,
        Podiums = podiums
    };
}
