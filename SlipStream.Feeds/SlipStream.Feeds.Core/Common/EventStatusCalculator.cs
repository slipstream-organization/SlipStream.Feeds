using SlipStream.Feeds.Domain.Common;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Core.Common;

public static class EventStatusCalculator
{
    public const string Upcoming = "upcoming";
    public const string Live = "live";
    public const string Completed = "completed";
    
    public static string GetSessionStatus(RaceSession session, DateTime nowUtc)
    {
        var end = GetSessionEnd(session);

        if (nowUtc < session.StartAtUtc)
        {
            return Upcoming;
        }

        if (nowUtc < end)
        {
            return Live;
        }

        return Completed;
    }

    public static string GetRaceStatus(Race race, DateTime nowUtc)
    {
        if (race.Sessions.Count == 0)
        {
            return Upcoming;
        }

        foreach (var session in race.Sessions)
        {
            if (GetSessionStatus(session, nowUtc) == Live)
            {
                return Live;
            }
        }

        var finalSession = race.Sessions.FirstOrDefault(s => s.Kind == SessionKind.RACE)
                           ?? race.Sessions.OrderBy(s => s.StartAtUtc).Last();

        if (GetSessionStatus(finalSession, nowUtc) == Completed)
        {
            return Completed;
        }

        return Upcoming;
    }

    private static DateTime GetSessionEnd(RaceSession session)
    {
        if (session.EndAtUtc != default)
        {
            return session.EndAtUtc;
        }

        var duration = session.Kind switch
        {
            SessionKind.FP1 or SessionKind.FP2 or SessionKind.FP3 => TimeSpan.FromMinutes(90),
            SessionKind.SQ => TimeSpan.FromHours(2),
            SessionKind.QUALI => TimeSpan.FromHours(2),
            SessionKind.SPRINT => TimeSpan.FromHours(2),
            SessionKind.RACE => TimeSpan.FromHours(3),
            SessionKind.TEST => TimeSpan.FromHours(9),
            _ => TimeSpan.FromHours(3)
        };

        return session.StartAtUtc + duration;
    }
    
}