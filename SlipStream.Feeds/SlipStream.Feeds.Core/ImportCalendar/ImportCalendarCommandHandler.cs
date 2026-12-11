using System.Globalization;
using System.Text;
using MediatR;
using Microsoft.Extensions.Logging;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Core.DTOs.Race;
using SlipStream.Feeds.Domain.Common;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.ImportCalendar;

public class ImportCalendarCommand : IRequest
{
    public int Season { get; set; }
}

public class ImportCalendarCommandHandler : IRequestHandler<ImportCalendarCommand>
{
    private const int MeetingDateToleranceDays = 1;

    private static readonly Dictionary<string, SessionKind> OpenF1SessionKinds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Practice 1"] = SessionKind.FP1,
        ["Practice 2"] = SessionKind.FP2,
        ["Practice 3"] = SessionKind.FP3,
        ["Sprint Qualifying"] = SessionKind.SQ,
        ["Sprint Shootout"] = SessionKind.SQ,
        ["Sprint"] = SessionKind.SPRINT,
        ["Qualifying"] = SessionKind.QUALI,
        ["Race"] = SessionKind.RACE
    };

    private readonly IJolpicaClient _jolpicaClient;
    private readonly IOpenF1Client _openF1Client;
    private readonly IRaceRepository _raceRepository;
    private readonly ILogger<ImportCalendarCommandHandler> _logger;

    public ImportCalendarCommandHandler(
        IJolpicaClient jolpicaClient,
        IOpenF1Client openF1Client,
        IRaceRepository raceRepository,
        ILogger<ImportCalendarCommandHandler> logger)
    {
        _jolpicaClient = jolpicaClient;
        _openF1Client = openF1Client;
        _raceRepository = raceRepository;
        _logger = logger;
    }

    public async Task Handle(ImportCalendarCommand request, CancellationToken cancellationToken)
    {
        var season = request.Season;

        var calendar = await _jolpicaClient.GetRacesOfSeason(season, cancellationToken);
        var meetings = await _openF1Client.GetMeetings(season, cancellationToken);
        var openF1Sessions = await _openF1Client.GetSessions(season, cancellationToken);

        var sessionsByMeeting = openF1Sessions
            .Where(s => s.MeetingKey is not null)
            .ToLookup(s => s.MeetingKey!.Value);

        var testingMeetings = meetings.Where(IsTesting).ToList();
        var grandPrixMeetings = meetings.Where(m => !IsTesting(m) && m.DateStart is not null).ToList();

        var usedMeetings = new HashSet<int>();
        var unmatchedRaces = new List<string>();
        var unmatchedSessions = new List<string>();
        var races = new List<Race>();

        foreach (var dto in calendar)
        {
            var race = BuildRace(season, dto);

            var meeting = FindMeeting(grandPrixMeetings, race.StartDate, usedMeetings);
            if (meeting is null)
            {
                unmatchedRaces.Add($"R{dto.Round} {dto.RaceName}");
            }
            else
            {
                usedMeetings.Add(meeting.MeetingKey);
                ApplyMeeting(race, meeting, sessionsByMeeting[meeting.MeetingKey], unmatchedSessions);
            }

            races.Add(race);
        }

        foreach (var meeting in testingMeetings)
        {
            races.Add(BuildTestingRace(season, meeting, sessionsByMeeting[meeting.MeetingKey], calendar));
        }

        await _raceRepository.UpsertRaces(races, cancellationToken);

        var unmatchedMeetings = grandPrixMeetings
            .Where(m => !usedMeetings.Contains(m.MeetingKey))
            .Select(m => $"{m.MeetingKey} {m.MeetingName}")
            .ToList();

        _logger.LogInformation(
            "Calendar {Season} imported: {RaceCount} races, {TestingCount} testing events, {SessionCount} sessions",
            season,
            races.Count(r => !r.IsTesting),
            races.Count(r => r.IsTesting),
            races.Sum(r => r.Sessions.Count));

        if (unmatchedRaces.Count > 0)
        {
            _logger.LogWarning("Races without OpenF1 meeting ({Count}): {Races}",
                unmatchedRaces.Count, string.Join(", ", unmatchedRaces));
        }

        if (unmatchedMeetings.Count > 0)
        {
            _logger.LogWarning("OpenF1 meetings without Jolpica race ({Count}): {Meetings}",
                unmatchedMeetings.Count, string.Join(", ", unmatchedMeetings));
        }

        if (unmatchedSessions.Count > 0)
        {
            _logger.LogWarning("OpenF1 sessions not matched ({Count}): {Sessions}",
                unmatchedSessions.Count, string.Join(", ", unmatchedSessions));
        }
    }

    private static Race BuildRace(int season, RaceDto dto)
    {
        var sessions = dto.Sessions
            .Select(s => new RaceSession
            {
                Kind = s.Kind,
                StartAtUtc = s.StartAtUtc,
                EndAtUtc = s.StartAtUtc + EstimatedDuration(s.Kind)
            })
            .OrderBy(s => s.StartAtUtc)
            .ToList();

        return new Race
        {
            Season = season,
            Round = dto.Round,
            Slug = Slugify(dto.RaceName),
            Name = dto.RaceName,
            CircuitId = dto.Circuit.CircuitId,
            Country = dto.Circuit.Country,
            City = dto.Circuit.City,
            StartDate = DateOnly.FromDateTime(sessions.First().StartAtUtc),
            EndDate = DateOnly.FromDateTime(sessions.Last().StartAtUtc),
            IsTesting = false,
            IsSprint = sessions.Any(s => s.Kind == SessionKind.SPRINT),
            Sessions = sessions
        };
    }

    private static OpenF1MeetingDto? FindMeeting(
        List<OpenF1MeetingDto> meetings,
        DateOnly raceStart,
        HashSet<int> usedMeetings)
    {
        return meetings
            .Where(m => !usedMeetings.Contains(m.MeetingKey))
            .Select(m => new
            {
                Meeting = m,
                Diff = Math.Abs(DateOnly.FromDateTime(m.DateStart!.Value.UtcDateTime).DayNumber - raceStart.DayNumber)
            })
            .Where(x => x.Diff <= MeetingDateToleranceDays)
            .OrderBy(x => x.Diff)
            .Select(x => x.Meeting)
            .FirstOrDefault();
    }

    private static void ApplyMeeting(
        Race race,
        OpenF1MeetingDto meeting,
        IEnumerable<OpenF1SessionDto> meetingSessions,
        List<string> unmatchedSessions)
    {
        race.MeetingKey = meeting.MeetingKey;
        race.OfficialName = meeting.MeetingOfficialName;
        race.Label = meeting.CountryCode;

        foreach (var openF1Session in meetingSessions)
        {
            var session = openF1Session.SessionName is not null
                          && OpenF1SessionKinds.TryGetValue(openF1Session.SessionName, out var kind)
                ? race.Sessions.FirstOrDefault(s => s.Kind == kind)
                : null;

            if (session is null)
            {
                unmatchedSessions.Add($"{race.Name}: {openF1Session.SessionName} ({openF1Session.SessionKey})");
                continue;
            }

            session.SessionKey = openF1Session.SessionKey;
            if (openF1Session.DateEnd is not null)
            {
                session.EndAtUtc = openF1Session.DateEnd.Value.UtcDateTime;
            }
        }
    }

    private static Race BuildTestingRace(
        int season,
        OpenF1MeetingDto meeting,
        IEnumerable<OpenF1SessionDto> meetingSessions,
        List<RaceDto> calendar)
    {
        var sessions = meetingSessions
            .Where(s => s.DateStart is not null)
            .Select(s => new RaceSession
            {
                Kind = SessionKind.TEST,
                SessionKey = s.SessionKey,
                StartAtUtc = s.DateStart!.Value.UtcDateTime,
                EndAtUtc = s.DateEnd?.UtcDateTime ?? s.DateStart.Value.UtcDateTime + EstimatedDuration(SessionKind.TEST)
            })
            .OrderBy(s => s.StartAtUtc)
            .ToList();

        var name = meeting.MeetingName ?? "Pre-Season Testing";
        var start = meeting.DateStart?.UtcDateTime ?? sessions.FirstOrDefault()?.StartAtUtc ?? DateTime.UtcNow;
        var end = meeting.DateEnd?.UtcDateTime ?? sessions.LastOrDefault()?.EndAtUtc ?? start;

        var circuit = calendar
            .Select(r => r.Circuit)
            .FirstOrDefault(c =>
                string.Equals(c.City, meeting.CircuitShortName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.City, meeting.Location, StringComparison.OrdinalIgnoreCase));

        return new Race
        {
            Season = season,
            Round = 0,
            Slug = $"{Slugify(name)}-{meeting.MeetingKey}",
            Name = name,
            OfficialName = meeting.MeetingOfficialName,
            Label = meeting.CountryCode,
            CircuitId = circuit?.CircuitId ?? Slugify(meeting.CircuitShortName ?? meeting.Location ?? "unknown"),
            Country = circuit?.Country ?? meeting.CountryName ?? meeting.CountryCode ?? string.Empty,
            City = circuit?.City ?? meeting.Location ?? string.Empty,
            StartDate = DateOnly.FromDateTime(start),
            EndDate = DateOnly.FromDateTime(end),
            IsTesting = true,
            IsSprint = false,
            MeetingKey = meeting.MeetingKey,
            Sessions = sessions
        };
    }

    private static bool IsTesting(OpenF1MeetingDto meeting) =>
        (meeting.MeetingName?.Contains("Testing", StringComparison.OrdinalIgnoreCase) ?? false) ||
        (meeting.MeetingOfficialName?.Contains("Testing", StringComparison.OrdinalIgnoreCase) ?? false);

    private static TimeSpan EstimatedDuration(SessionKind kind) => kind switch
    {
        SessionKind.SQ => TimeSpan.FromMinutes(45),
        SessionKind.RACE => TimeSpan.FromHours(2),
        SessionKind.TEST => TimeSpan.FromHours(9),
        _ => TimeSpan.FromHours(1)
    };

    private static string Slugify(string value)
    {
        var normalized = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        var lastDash = true;

        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(c))
            {
                builder.Append(char.ToLowerInvariant(c));
                lastDash = false;
            }
            else if (!lastDash)
            {
                builder.Append('-');
                lastDash = true;
            }
        }

        return builder.ToString().TrimEnd('-');
    }
}
