using Moq;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs.Team;
using SlipStream.Feeds.Core.GetConstructorsStandings;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Tests.GetConstructorStandings;

public class GetConstructorStandingsQueryHandlerTests
{
    private const int Season = 2026;

    private readonly Mock<ITeamRepository> _teamRepository = new();
    private readonly Mock<IStandingRepository> _standingRepository = new();
    private readonly Mock<IRaceRepository> _raceRepository = new();
    private readonly GetConstructorStandingsQueryHandler _handler;

    private List<Team> _teams = new()
    {
        new() { Id = "mclaren", Name = "McLaren" },
        new() { Id = "ferrari", Name = "Ferrari" },
        new() { Id = "mercedes", Name = "Mercedes" }
    };

    private List<ConstructorStanding> _standings = new()
    {
        Standing("mclaren", round: 1, position: 1, points: 43, wins: 1, podiums: 2),
        Standing("ferrari", round: 1, position: 2, points: 30, wins: 0, podiums: 1),
        Standing("mercedes", round: 1, position: 3, points: 12, wins: 0, podiums: 0),
        Standing("mclaren", round: 2, position: 2, points: 61, wins: 1, podiums: 3),
        Standing("ferrari", round: 2, position: 1, points: 73, wins: 1, podiums: 3),
        Standing("mercedes", round: 2, position: 3, points: 30, wins: 0, podiums: 0)
    };

    public GetConstructorStandingsQueryHandlerTests()
    {
        _teamRepository.Setup(x => x.GetTeamsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => _teams);
        _standingRepository.Setup(x => x.GetConstructorStandingAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _standings);

        _handler = new GetConstructorStandingsQueryHandler(_teamRepository.Object, _standingRepository.Object, _raceRepository.Object);
    }

    private Task<TeamTableResponse> Run() =>
        _handler.Handle(new GetConstructorStandingsQuery { Season = Season }, CancellationToken.None);

    [Fact]
    public async Task Handle_RequestsStandingsForSeason()
    {
        await Run();

        _standingRepository.Verify(x => x.GetConstructorStandingAsync(Season, It.IsAny<CancellationToken>()), Times.Once);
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

        Assert.Equal(new[] { "ferrari", "mclaren", "mercedes" }, result.Table.Select(r => r.Id));
        Assert.Equal(new[] { 1, 2, 3 }, result.Table.Select(r => r.Position));
    }

    [Fact]
    public async Task Handle_MapsTeamRow()
    {
        var result = await Run();

        var row = result.Table.First();
        Assert.Equal("ferrari", row.Id);
        Assert.Equal("Ferrari", row.Name);
        Assert.Equal(73, row.Points);
        Assert.Equal(1, row.Wins);
        Assert.Equal(3, row.Podiums);
    }

    [Fact]
    public async Task Handle_UnknownTeam_NameIsNull_AndNotInHistory()
    {
        _standings.Add(Standing("audi", round: 2, position: 4, points: 2, wins: 0, podiums: 0));

        var result = await Run();

        Assert.Null(Assert.Single(result.Table, r => r.Id == "audi").Name);
        Assert.False(result.History.Series.ContainsKey("audi"));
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
    public async Task Handle_HistorySeriesKeyedByTeamId()
    {
        var result = await Run();

        Assert.Equal(new[] { "ferrari", "mclaren", "mercedes" }, result.History.Series.Keys.OrderBy(k => k));
        Assert.Equal(new double?[] { 43, 61 }, result.History.Series["mclaren"].Points);
        Assert.Equal(new int?[] { 1, 2 }, result.History.Series["mclaren"].Positions);
    }

    [Fact]
    public async Task Handle_TeamMissingInRound_HasNullInHistory()
    {
        _teams.Add(new() { Id = "cadillac", Name = "Cadillac" });
        _standings.Add(Standing("cadillac", round: 2, position: 4, points: 1, wins: 0, podiums: 0));

        var result = await Run();

        Assert.Equal(new double?[] { null, 1 }, result.History.Series["cadillac"].Points);
        Assert.Equal(new int?[] { null, 4 }, result.History.Series["cadillac"].Positions);
    }

    [Fact]
    public async Task Handle_TeamWithoutStandings_IsNotInHistory()
    {
        _teams.Add(new() { Id = "cadillac", Name = "Cadillac" });

        var result = await Run();

        Assert.False(result.History.Series.ContainsKey("cadillac"));
    }

    private static ConstructorStanding Standing(string teamId, int round, int position, double points, int wins, int podiums) => new()
    {
        Season = Season,
        TeamId = teamId,
        Round = round,
        Position = position,
        Points = points,
        Wins = wins,
        Podiums = podiums
    };
}
