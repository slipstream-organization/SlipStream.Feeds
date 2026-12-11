using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;
using SlipStream.Feeds.Core.DTOs.Race;
using SlipStream.Feeds.Core.ImportStandings;
using SlipStream.Feeds.Domain.Entities;
using Xunit;

namespace SlipStream.Feeds.Core.Tests.ImportStandings;

public class ImportStandingsCommandHandlerTests
{
    private readonly Mock<IJolpicaClient> _jolpica = new();
    private readonly Mock<IOpenF1Client> _openF1 = new();
    private readonly Mock<IStandingRepository> _standingRepository = new();
    private readonly Mock<IDriverRepository> _driverRepository = new();
    private readonly Mock<ITeamRepository> _teamRepository = new();
    private readonly ImportStandingsCommandHandler _handler;

    public ImportStandingsCommandHandlerTests()
    {
        _jolpica.Setup(x => x.GetLastRound(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);
        _jolpica.Setup(x => x.GetTeams(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Team>
            {
                new() { Id = "mclaren", Name = "McLaren" },
                new() { Id = "ferrari", Name = "Ferrari" }
            });
        _jolpica.Setup(x => x.GetDrivers(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Driver>());
        _jolpica.Setup(x => x.GetDriverStandings(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DriverStanding>());
        _jolpica.Setup(x => x.GetConstructorStandings(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ConstructorStanding>());
        _jolpica.Setup(x => x.GetDriverOnPosition(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DriversOnPositionResponse>());

        _openF1.Setup(x => x.GetSessions(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<OpenF1SessionDto>());
        _openF1.Setup(x => x.GetDrivers(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DriverOpenF1Dto>());

        _standingRepository.Setup(x => x.GetDriveStandingAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DriverStanding>());
        _standingRepository.Setup(x => x.GetConstructorStandingAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ConstructorStanding>());

        _handler = new ImportStandingsCommandHandler(
            _jolpica.Object,
            _openF1.Object,
            NullLogger<ImportStandingsCommandHandler>.Instance,
            _standingRepository.Object,
            _driverRepository.Object,
            _teamRepository.Object);
    }

    [Fact]
    public async Task Handle_SavesDriversTeamsAndStandings()
    {
        await _handler.Handle(new ImportStandingsCommand { Season = 2026 }, CancellationToken.None);

        _driverRepository.Verify(x => x.SaveAsync(It.IsAny<List<Driver>>(), It.IsAny<CancellationToken>()), Times.Once);
        _teamRepository.Verify(x => x.SaveChanges(It.IsAny<List<Team>>(), It.IsAny<CancellationToken>()), Times.Once);
        _standingRepository.Verify(x => x.AddRoundAsync(
            2026,
            It.IsAny<List<DriverStanding>>(),
            It.IsAny<List<ConstructorStanding>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("mclaren")]
    [InlineData("ferrari")]
    public async Task Handle_RequestsDriversForEachTeam(string teamId)
    {
        await _handler.Handle(new ImportStandingsCommand { Season = 2026 }, CancellationToken.None);

        _jolpica.Verify(x => x.GetDrivers(2026, teamId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_SavesDriversFromAllTeams()
    {
        _jolpica.Setup(x => x.GetDrivers(2026, "mclaren", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Driver> { new() { Id = "norris" }, new() { Id = "piastri" } });
        _jolpica.Setup(x => x.GetDrivers(2026, "ferrari", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Driver> { new() { Id = "leclerc" } });

        await _handler.Handle(new ImportStandingsCommand { Season = 2026 }, CancellationToken.None);

        _driverRepository.Verify(x => x.SaveAsync(
            It.Is<List<Driver>>(d => d.Count == 3),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_DriverFromTwoTeams_IsSavedOnce()
    {
        _jolpica.Setup(x => x.GetDrivers(2026, "mclaren", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Driver> { new() { Id = "norris" }, new() { Id = "tsunoda" } });
        _jolpica.Setup(x => x.GetDrivers(2026, "ferrari", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Driver> { new() { Id = "tsunoda" }, new() { Id = "leclerc" } });

        await _handler.Handle(new ImportStandingsCommand { Season = 2026 }, CancellationToken.None);

        _driverRepository.Verify(x => x.SaveAsync(
            It.Is<List<Driver>>(d => d.Count == 3 && d.Count(x => x.Id == "tsunoda") == 1),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task Handle_RequestsResultsForPodiumPosition(int position)
    {
        await _handler.Handle(new ImportStandingsCommand { Season = 2026 }, CancellationToken.None);

        _jolpica.Verify(x => x.GetDriverOnPosition(2026, position, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_CountsDriverPodiums()
    {
        var norris = new DriverStanding { DriverId = "norris", Round = 2 };
        var stroll = new DriverStanding { DriverId = "stroll", Round = 2 };

        _jolpica.Setup(x => x.GetDriverStandings(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DriverStanding> { norris, stroll });

        _jolpica.Setup(x => x.GetDriverOnPosition(2026, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DriversOnPositionResponse>
            {
                new() { Round = 1, DriverId = "norris", TeamId = "mclaren" },
                new() { Round = 2, DriverId = "norris", TeamId = "mclaren" }
            });

        await _handler.Handle(new ImportStandingsCommand { Season = 2026 }, CancellationToken.None);

        Assert.Equal(2, norris.Podiums);
        Assert.Equal(0, stroll.Podiums);
    }

    [Fact]
    public async Task Handle_WhenApiFails_DoesNotSave()
    {
        _jolpica.Setup(x => x.GetDriverOnPosition(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException());

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            _handler.Handle(new ImportStandingsCommand { Season = 2026 }, CancellationToken.None));

        _driverRepository.Verify(x => x.SaveAsync(It.IsAny<List<Driver>>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}