using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs.Race;
using SlipStream.Feeds.Core.ImportCalendar;
using SlipStream.Feeds.Domain.Common;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Tests.ImportCalendar;

public class ImportCalendarCommandHandlerTests
{
    private const int Season = 2026;

    private readonly Mock<IJolpicaClient> _jolpica = new();
    private readonly Mock<IOpenF1Client> _openF1 = new();
    private readonly Mock<IRaceRepository> _raceRepository = new();
    private readonly ImportCalendarCommandHandler _handler;

    private List<RaceDto> _calendar = new();
    private List<OpenF1MeetingDto> _meetings = new();
    private List<OpenF1SessionDto> _sessions = new();
    private List<Race> _saved = new();

    public ImportCalendarCommandHandlerTests()
    {
        _jolpica.Setup(x => x.GetRacesOfSeason(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _calendar);
        _openF1.Setup(x => x.GetMeetings(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _meetings);
        _openF1.Setup(x => x.GetSessions(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _sessions);
        _raceRepository.Setup(x => x.UpsertRaces(It.IsAny<List<Race>>(), It.IsAny<CancellationToken>()))
            .Callback<List<Race>, CancellationToken>((races, _) => _saved = races)
            .Returns(Task.CompletedTask);

        _handler = new ImportCalendarCommandHandler(
            _jolpica.Object,
            _openF1.Object,
            _raceRepository.Object,
            NullLogger<ImportCalendarCommandHandler>.Instance);
    }

    private Task Run() => _handler.Handle(new ImportCalendarCommand { Season = Season }, CancellationToken.None);

    // ---------- Jolpica calendar ----------

    [Fact]
    public async Task Handle_RequestsDataForSeason()
    {
        await Run();

        _jolpica.Verify(x => x.GetRacesOfSeason(Season, It.IsAny<CancellationToken>()), Times.Once);
        _openF1.Verify(x => x.GetMeetings(Season, It.IsAny<CancellationToken>()), Times.Once);
        _openF1.Verify(x => x.GetSessions(Season, It.IsAny<CancellationToken>()), Times.Once);
        _raceRepository.Verify(x => x.UpsertRaces(It.IsAny<List<Race>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_BuildsRaceFromJolpica()
    {
        _calendar = new() { Australia() };

        await Run();

        var race = Assert.Single(_saved);
        Assert.Equal(Season, race.Season);
        Assert.Equal(1, race.Round);
        Assert.Equal("australian-grand-prix", race.Slug);
        Assert.Equal("Australian Grand Prix", race.Name);
        Assert.Equal("albert_park", race.CircuitId);
        Assert.Equal("Australia", race.Country);
        Assert.Equal("Melbourne", race.City);
        Assert.Equal(new DateOnly(2026, 3, 6), race.StartDate);
        Assert.Equal(new DateOnly(2026, 3, 8), race.EndDate);
        Assert.False(race.IsTesting);
        Assert.False(race.IsSprint);
        Assert.Equal(
            new[] { SessionKind.FP1, SessionKind.FP2, SessionKind.FP3, SessionKind.QUALI, SessionKind.RACE },
            race.Sessions.Select(s => s.Kind));
    }

    [Fact]
    public async Task Handle_SprintWeekend_IsSprint()
    {
        _calendar = new() { China() };

        await Run();

        Assert.True(Assert.Single(_saved).IsSprint);
    }

    [Fact]
    public async Task Handle_SessionsAreSortedByStartTime()
    {
        _calendar = new() { China() };

        await Run();

        var sessions = Assert.Single(_saved).Sessions;
        Assert.Equal(sessions.OrderBy(s => s.StartAtUtc).Select(s => s.Kind), sessions.Select(s => s.Kind));
    }

    [Theory]
    [InlineData("São Paulo Grand Prix", "sao-paulo-grand-prix")]
    [InlineData("Emilia Romagna Grand Prix", "emilia-romagna-grand-prix")]
    [InlineData("Mexico City Grand Prix", "mexico-city-grand-prix")]
    public async Task Handle_SlugIsNormalizedRaceName(string raceName, string expectedSlug)
    {
        var dto = Australia();
        dto.RaceName = raceName;
        _calendar = new() { dto };

        await Run();

        Assert.Equal(expectedSlug, Assert.Single(_saved).Slug);
    }

    [Fact]
    public async Task Handle_WithoutOpenF1Meeting_EstimatesSessionEnd()
    {
        _calendar = new() { Australia() };

        await Run();

        var race = Assert.Single(_saved);
        Assert.Null(race.MeetingKey);
        Assert.Null(race.OfficialName);
        Assert.All(race.Sessions, s => Assert.Null(s.SessionKey));
        Assert.Equal(TimeSpan.FromHours(1), Session(race, SessionKind.FP1).Duration());
        Assert.Equal(TimeSpan.FromHours(2), Session(race, SessionKind.RACE).Duration());
    }

    // ---------- OpenF1 matching ----------

    [Fact]
    public async Task Handle_MatchedMeeting_WritesOfficialNameLabelAndKey()
    {
        _calendar = new() { Australia() };
        _meetings = new() { AustraliaMeeting() };

        await Run();

        var race = Assert.Single(_saved);
        Assert.Equal(1279, race.MeetingKey);
        Assert.Equal("FORMULA 1 QATAR AIRWAYS AUSTRALIAN GRAND PRIX 2026", race.OfficialName);
        Assert.Equal("Australian Grand Prix", race.Label);
    }

    [Fact]
    public async Task Handle_MatchedMeeting_WritesSessionKeysAndEndTimes()
    {
        _calendar = new() { Australia() };
        _meetings = new() { AustraliaMeeting() };
        _sessions = new()
        {
            OpenF1Session(11227, 1279, "Practice 1", "2026-03-06T01:30:00Z", "2026-03-06T02:30:00Z"),
            OpenF1Session(11234, 1279, "Race", "2026-03-08T04:00:00Z", "2026-03-08T05:42:00Z")
        };

        await Run();

        var race = Assert.Single(_saved);
        var fp1 = Session(race, SessionKind.FP1);
        var gp = Session(race, SessionKind.RACE);

        Assert.Equal(11227, fp1.SessionKey);
        Assert.Equal(Utc("2026-03-06T02:30:00Z"), fp1.EndAtUtc);
        Assert.Equal(11234, gp.SessionKey);
        Assert.Equal(Utc("2026-03-08T05:42:00Z"), gp.EndAtUtc);
        Assert.Null(Session(race, SessionKind.FP2).SessionKey);
    }

    [Fact]
    public async Task Handle_MatchedMeeting_KeepsJolpicaStartTime()
    {
        _calendar = new() { Australia() };
        _meetings = new() { AustraliaMeeting() };
        _sessions = new()
        {
            OpenF1Session(11227, 1279, "Practice 1", "2026-03-06T01:00:00Z", "2026-03-06T02:30:00Z")
        };

        await Run();

        Assert.Equal(Utc("2026-03-06T01:30:00Z"), Session(Assert.Single(_saved), SessionKind.FP1).StartAtUtc);
    }

    [Theory]
    [InlineData("Sprint Qualifying", SessionKind.SQ)]
    [InlineData("Sprint Shootout", SessionKind.SQ)]
    [InlineData("Sprint", SessionKind.SPRINT)]
    [InlineData("Qualifying", SessionKind.QUALI)]
    public async Task Handle_MapsOpenF1SessionNames(string sessionName, SessionKind kind)
    {
        _calendar = new() { China() };
        _meetings = new() { Meeting(1280, "Chinese Grand Prix", "2026-03-13T03:30:00Z") };
        _sessions = new() { OpenF1Session(500, 1280, sessionName, "2026-03-14T03:00:00Z", "2026-03-14T04:00:00Z") };

        await Run();

        Assert.Equal(500, Session(Assert.Single(_saved), kind).SessionKey);
    }

    [Fact]
    public async Task Handle_SessionsOfOtherMeeting_AreIgnored()
    {
        _calendar = new() { Australia() };
        _meetings = new() { AustraliaMeeting() };
        _sessions = new() { OpenF1Session(999, 1280, "Practice 1", "2026-03-13T03:30:00Z", "2026-03-13T04:30:00Z") };

        await Run();

        Assert.Null(Session(Assert.Single(_saved), SessionKind.FP1).SessionKey);
    }

    [Theory]
    [InlineData("2026-03-05T22:00:00Z")] // day before FP1
    [InlineData("2026-03-06T01:30:00Z")] // same day
    [InlineData("2026-03-07T01:30:00Z")] // day after
    public async Task Handle_MeetingWithinOneDay_IsMatched(string meetingStart)
    {
        _calendar = new() { Australia() };
        _meetings = new() { Meeting(1279, "Australian Grand Prix", meetingStart) };

        await Run();

        Assert.Equal(1279, Assert.Single(_saved).MeetingKey);
    }

    [Theory]
    [InlineData("2026-03-04T01:30:00Z")]
    [InlineData("2026-03-08T01:30:00Z")]
    public async Task Handle_MeetingMoreThanOneDayAway_IsNotMatched(string meetingStart)
    {
        _calendar = new() { Australia() };
        _meetings = new() { Meeting(1279, "Australian Grand Prix", meetingStart) };

        await Run();

        Assert.Null(Assert.Single(_saved).MeetingKey);
    }

    [Fact]
    public async Task Handle_MeetingWithoutStartDate_IsNotMatched()
    {
        _calendar = new() { Australia() };
        var meeting = AustraliaMeeting();
        meeting.DateStart = null;
        _meetings = new() { meeting };

        await Run();

        Assert.Null(Assert.Single(_saved).MeetingKey);
    }

    [Fact]
    public async Task Handle_PicksClosestMeeting()
    {
        _calendar = new() { Australia() };
        _meetings = new()
        {
            Meeting(1, "Other", "2026-03-07T01:30:00Z"),
            Meeting(1279, "Australian Grand Prix", "2026-03-06T01:30:00Z")
        };

        await Run();

        Assert.Equal(1279, Assert.Single(_saved).MeetingKey);
    }

    [Fact]
    public async Task Handle_EachMeetingIsUsedOnce()
    {
        var first = Australia();
        var second = Australia();
        second.Round = 2;
        second.RaceName = "Second Grand Prix";
        _calendar = new() { first, second };
        _meetings = new() { AustraliaMeeting() };

        await Run();

        Assert.Equal(1, _saved.Count(r => r.MeetingKey == 1279));
    }

    // ---------- Testing ----------

    [Fact]
    public async Task Handle_TestingMeeting_IsSavedAsRoundZeroWithTestSessions()
    {
        _calendar = new() { Bahrain() };
        _meetings = new() { TestingMeeting(1304, 1) };
        _sessions = new()
        {
            OpenF1Session(11465, 1304, "Day 1", "2026-02-11T07:00:00Z", "2026-02-11T16:00:00Z"),
            OpenF1Session(11466, 1304, "Day 2", "2026-02-12T07:00:00Z", "2026-02-12T16:00:00Z"),
            OpenF1Session(11467, 1304, "Day 3", "2026-02-13T07:00:00Z", "2026-02-13T16:00:00Z")
        };

        await Run();

        var testing = Assert.Single(_saved, r => r.IsTesting);
        Assert.Equal(0, testing.Round);
        Assert.Equal(1304, testing.MeetingKey);
        Assert.Equal("FORMULA 1 ARAMCO PRE-SEASON TESTING 1 2026", testing.OfficialName);
        Assert.Equal("Pre-Season Testing", testing.Name);
        Assert.Equal(new DateOnly(2026, 2, 11), testing.StartDate);
        Assert.Equal(new DateOnly(2026, 2, 13), testing.EndDate);
        Assert.False(testing.IsSprint);
        Assert.Equal(3, testing.Sessions.Count);
        Assert.All(testing.Sessions, s => Assert.Equal(SessionKind.TEST, s.Kind));
        Assert.Equal(new int?[] { 11465, 11466, 11467 }, testing.Sessions.Select(s => s.SessionKey));
        Assert.Equal(Utc("2026-02-11T16:00:00Z"), testing.Sessions[0].EndAtUtc);
    }

    [Fact]
    public async Task Handle_TwoTestingMeetings_HaveUniqueSlugs()
    {
        _meetings = new() { TestingMeeting(1304, 1), TestingMeeting(1305, 2) };

        await Run();

        var testing = _saved.Where(r => r.IsTesting).ToList();
        Assert.Equal(2, testing.Count);
        Assert.Equal(2, testing.Select(r => r.Slug).Distinct().Count());
        Assert.Contains(testing, r => r.Slug == "pre-season-testing-1304");
        Assert.Contains(testing, r => r.Slug == "pre-season-testing-1305");
    }

    [Fact]
    public async Task Handle_TestingMeeting_IsNotMatchedToRace()
    {
        // Testing starts on the same day as the race weekend, but must stay a separate event.
        _calendar = new() { Australia() };
        var testing = TestingMeeting(1304, 1);
        testing.DateStart = DateTimeOffset.Parse("2026-03-06T01:30:00Z");
        _meetings = new() { testing };

        await Run();

        Assert.Null(Assert.Single(_saved, r => !r.IsTesting).MeetingKey);
        Assert.Single(_saved, r => r.IsTesting);
    }

    [Fact]
    public async Task Handle_TestingOnCalendarCircuit_ReusesJolpicaCircuit()
    {
        _calendar = new() { Bahrain() };
        _meetings = new() { TestingMeeting(1304, 1) };

        await Run();

        var testing = Assert.Single(_saved, r => r.IsTesting);
        Assert.Equal("bahrain", testing.CircuitId);
        Assert.Equal("Sakhir", testing.City);
        Assert.Equal("Bahrain", testing.Country);
    }

    [Fact]
    public async Task Handle_TestingOnUnknownCircuit_UsesOpenF1Circuit()
    {
        _meetings = new() { TestingMeeting(1304, 1) };

        await Run();

        var testing = Assert.Single(_saved);
        Assert.Equal("sakhir", testing.CircuitId);
        Assert.Equal("Bahrain", testing.Country);
    }

    // ---------- Idempotency / failures ----------

    [Fact]
    public async Task Handle_RunTwice_ProducesSameKeys()
    {
        _calendar = new() { Australia(), China() };
        _meetings = new() { AustraliaMeeting(), TestingMeeting(1304, 1) };

        await Run();
        var first = _saved.Select(r => (r.Season, r.Slug, r.MeetingKey)).ToList();
        await Run();
        var second = _saved.Select(r => (r.Season, r.Slug, r.MeetingKey)).ToList();

        Assert.Equal(first, second);
        Assert.Equal(first.Count, first.Distinct().Count());
    }

    [Fact]
    public async Task Handle_WhenOpenF1Fails_DoesNotSave()
    {
        _openF1.Setup(x => x.GetSessions(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException());

        await Assert.ThrowsAsync<HttpRequestException>(Run);

        _raceRepository.Verify(x => x.UpsertRaces(It.IsAny<List<Race>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenJolpicaFails_DoesNotSave()
    {
        _jolpica.Setup(x => x.GetRacesOfSeason(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException());

        await Assert.ThrowsAsync<HttpRequestException>(Run);

        _raceRepository.Verify(x => x.UpsertRaces(It.IsAny<List<Race>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- Test data (2026 season) ----------

    private static RaceDto Australia() => new()
    {
        Round = 1,
        RaceName = "Australian Grand Prix",
        Circuit = new Circuit { CircuitId = "albert_park", CircuitName = "Albert Park", Country = "Australia", City = "Melbourne" },
        Sessions = new()
        {
            JolpicaSession(SessionKind.FP1, "2026-03-06T01:30:00Z"),
            JolpicaSession(SessionKind.FP2, "2026-03-06T05:00:00Z"),
            JolpicaSession(SessionKind.FP3, "2026-03-07T01:30:00Z"),
            JolpicaSession(SessionKind.QUALI, "2026-03-07T05:00:00Z"),
            JolpicaSession(SessionKind.RACE, "2026-03-08T04:00:00Z")
        }
    };

    private static RaceDto China() => new()
    {
        Round = 2,
        RaceName = "Chinese Grand Prix",
        Circuit = new Circuit { CircuitId = "shanghai", CircuitName = "Shanghai International Circuit", Country = "China", City = "Shanghai" },
        // Deliberately out of order, the way Jolpica returns them.
        Sessions = new()
        {
            JolpicaSession(SessionKind.FP1, "2026-03-13T03:30:00Z"),
            JolpicaSession(SessionKind.QUALI, "2026-03-14T07:00:00Z"),
            JolpicaSession(SessionKind.SPRINT, "2026-03-14T03:00:00Z"),
            JolpicaSession(SessionKind.SQ, "2026-03-13T07:30:00Z"),
            JolpicaSession(SessionKind.RACE, "2026-03-15T07:00:00Z")
        }
    };

    private static RaceDto Bahrain() => new()
    {
        Round = 4,
        RaceName = "Bahrain Grand Prix",
        Circuit = new Circuit { CircuitId = "bahrain", CircuitName = "Bahrain International Circuit", Country = "Bahrain", City = "Sakhir" },
        Sessions = new()
        {
            JolpicaSession(SessionKind.FP1, "2026-04-10T11:30:00Z"),
            JolpicaSession(SessionKind.RACE, "2026-04-12T15:00:00Z")
        }
    };

    private static OpenF1MeetingDto AustraliaMeeting() =>
        Meeting(1279, "Australian Grand Prix", "2026-03-06T01:30:00Z",
            "FORMULA 1 QATAR AIRWAYS AUSTRALIAN GRAND PRIX 2026");

    private static OpenF1MeetingDto TestingMeeting(int key, int number) => new()
    {
        MeetingKey = key,
        MeetingName = "Pre-Season Testing",
        MeetingOfficialName = $"FORMULA 1 ARAMCO PRE-SEASON TESTING {number} 2026",
        Location = "Bahrain",
        CountryCode = "BRN",
        CountryName = "Bahrain",
        CircuitShortName = "Sakhir",
        DateStart = DateTimeOffset.Parse(number == 1 ? "2026-02-11T07:00:00Z" : "2026-02-18T07:00:00Z"),
        DateEnd = DateTimeOffset.Parse(number == 1 ? "2026-02-13T16:00:00Z" : "2026-02-20T16:00:00Z")
    };

    private static OpenF1MeetingDto Meeting(int key, string name, string start, string? officialName = null) => new()
    {
        MeetingKey = key,
        MeetingName = name,
        MeetingOfficialName = officialName ?? name.ToUpperInvariant(),
        DateStart = DateTimeOffset.Parse(start)
    };

    private static OpenF1SessionDto OpenF1Session(int key, int meetingKey, string name, string start, string end) => new()
    {
        SessionKey = key,
        MeetingKey = meetingKey,
        SessionName = name,
        DateStart = DateTimeOffset.Parse(start),
        DateEnd = DateTimeOffset.Parse(end)
    };

    private static SessionDto JolpicaSession(SessionKind kind, string start) => new()
    {
        Kind = kind,
        StartAtUtc = Utc(start)
    };

    private static DateTime Utc(string value) => DateTimeOffset.Parse(value).UtcDateTime;

    private static RaceSession Session(Race race, SessionKind kind) => race.Sessions.Single(s => s.Kind == kind);
}

internal static class RaceSessionExtensions
{
    public static TimeSpan Duration(this RaceSession session) => session.EndAtUtc - session.StartAtUtc;
}
