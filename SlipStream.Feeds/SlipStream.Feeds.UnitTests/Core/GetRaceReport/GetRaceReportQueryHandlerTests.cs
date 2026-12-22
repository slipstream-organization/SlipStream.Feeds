using System.Text.Json;
using Moq;
using SlipStream.Common;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs;
using SlipStream.Feeds.Core.GetRaceReport;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Tests.GetRaceReport;

public class GetRaceReportQueryHandlerTests
{
    private const int Season = 2026;
    private const int Round = 1;

    private readonly Mock<IRaceRepository> _raceRepository = new();
    private readonly Mock<IRaceReportRepository> _raceReportRepository = new();
    private readonly GetRaceReportQueryHandler _handler;

    private readonly Race _race = new() { Id = Guid.NewGuid(), Season = Season, Round = Round };
    private RaceReport? _report;

    public GetRaceReportQueryHandlerTests()
    {
        _raceRepository.Setup(x => x.GetSeasonEvent(Season, Round, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _race);
        _raceReportRepository.Setup(x => x.GetRaceReport(_race.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _report);

        _handler = new GetRaceReportQueryHandler(_raceRepository.Object, _raceReportRepository.Object);
    }

    private Task<RaceReportResponse> Run(int round = Round) =>
        _handler.Handle(new GetRaceReportQuery { Year = Season, Round = round }, CancellationToken.None);

    [Fact]
    public async Task Handle_ReportExists_ReturnsStoredReport()
    {
        var stored = new RaceReportResponse
        {
            Laps = 58,
            Positions = new() { ["RUS"] = new() { 1, 2, null } },
            Neutralisations = new() { new() { Kind = "vsc", FromLap = 12, ToLap = 14 } }
        };
        _report = new RaceReport
        {
            RaceId = _race.Id,
            Laps = 58,
            Data = JsonSerializer.Serialize(stored, new JsonSerializerOptions(JsonSerializerDefaults.Web))
        };

        var response = await Run();

        Assert.Equal(Round, response.Round);
        Assert.Equal(58, response.Laps);
        Assert.Equal(new int?[] { 1, 2, null }, response.Positions["RUS"]);
        Assert.Equal("vsc", response.Neutralisations[0].Kind);
    }

    [Fact]
    public async Task Handle_NoReport_ThrowsNotFound()
    {
        _report = null;

        await Assert.ThrowsAsync<NotFoundException>(() => Run());
    }

    [Fact]
    public async Task Handle_UnknownEvent_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => Run(round: 99));
        _raceReportRepository.Verify(x => x.GetRaceReport(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
