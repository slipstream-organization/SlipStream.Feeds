using Microsoft.EntityFrameworkCore;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Domain.Common;
using SlipStream.Feeds.Domain.Entities;
using SlipStream.Feeds.Infrastructure.Persistence;

namespace SlipStream.Feeds.Infrastructure.Repositories;

public class RaceRepository : IRaceRepository
{
    private readonly ApplicationDbContext _context;

    public RaceRepository(ApplicationDbContext context)
    {
        _context = context;
    }
    
    public async Task<List<Race>> GetRaces(CancellationToken cancellationToken)
    {
        return await _context.Races.ToListAsync();
    }

    public async Task<Race> GetRaceById(Guid id, CancellationToken cancellationToken)
    {
        return await _context.Races.FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<Race> GetRaceByRound(int season, int round, CancellationToken cancellationToken)
    {
        var race = await _context.Races.FirstOrDefaultAsync(r => r.Round == round && r.Season == season);
        return race;
    }

    public async Task UpsertRaces(List<Race> races, CancellationToken cancellationToken)
    {
        var seasons = races.Select(r => r.Season).Distinct().ToList();

        var currentRaces = await _context.Races
            .Include(r => r.Sessions)
            .Where(r => seasons.Contains(r.Season))
            .ToDictionaryAsync(r => (r.Season, r.Slug), cancellationToken);

        foreach (var race in races)
        {
            if (!currentRaces.TryGetValue((race.Season, race.Slug), out var existing))
            {
                _context.Races.Add(race);
                continue;
            }

            existing.Round = race.Round;
            existing.Name = race.Name;
            existing.OfficialName = race.OfficialName ?? existing.OfficialName;
            existing.Label = race.Label ?? existing.Label;
            existing.CircuitId = race.CircuitId;
            existing.Country = race.Country;
            existing.City = race.City;
            existing.StartDate = race.StartDate;
            existing.EndDate = race.EndDate;
            existing.IsTesting = race.IsTesting;
            existing.IsSprint = race.IsSprint;
            existing.MeetingKey = race.MeetingKey ?? existing.MeetingKey;

            foreach (var session in race.Sessions)
            {
                // Testing has several sessions of the same kind, so match by SessionKey first.
                var existingSession = session.SessionKey is not null
                    ? existing.Sessions.FirstOrDefault(s => s.SessionKey == session.SessionKey)
                    : null;

                if (existingSession is null && session.Kind != SessionKind.TEST)
                {
                    existingSession = existing.Sessions.FirstOrDefault(s => s.Kind == session.Kind);
                }

                if (existingSession is null)
                {
                    existing.Sessions.Add(session);
                    continue;
                }

                existingSession.StartAtUtc = session.StartAtUtc;

                // Without OpenF1 data the end time is only an estimate: keep the known one.
                if (session.SessionKey is not null || existingSession.SessionKey is null)
                {
                    existingSession.EndAtUtc = session.EndAtUtc;
                }

                existingSession.SessionKey = session.SessionKey ?? existingSession.SessionKey;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}