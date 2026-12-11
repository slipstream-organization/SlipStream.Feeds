using Microsoft.EntityFrameworkCore;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Domain.Entities;
using SlipStream.Feeds.Infrastructure.Persistence;

namespace SlipStream.Feeds.Infrastructure.Repositories;

public class RaceSessionsRepository : IRaceSessionsRepository
{
    private readonly ApplicationDbContext _context;

    public RaceSessionsRepository(ApplicationDbContext context)
    {
        _context = context;
    }
    
    public async Task<List<RaceSession>> GetRaceSessions(CancellationToken cancellationToken)
    {
        return await _context.Sessions.ToListAsync();
    }

    public async Task<RaceSession> GetRaceSessionById(Guid id, CancellationToken cancellationToken)
    {
        return await _context.Sessions.FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task UpsertRaceSessions(List<RaceSession> raceSessions, CancellationToken cancellationToken)
    {
        var raceIds = raceSessions.Select(s => s.Race.Id).Distinct().ToList();

        var races = await _context.Races
            .Where(r => raceIds.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, cancellationToken);

        var currentSessions = await _context.Sessions
            .Include(s => s.Race)
            .Where(s => raceIds.Contains(s.Race.Id))
            .ToDictionaryAsync(s => (s.Race.Id, s.Kind), cancellationToken);

        foreach (var session in raceSessions)
        {
            if (!currentSessions.TryGetValue((session.Race.Id, session.Kind), out var existing))
            {
                session.Race = races[session.Race.Id];
                _context.Sessions.Add(session);
                continue;
            }

            existing.StartAtUtc = session.StartAtUtc;

            if (session.EndAtUtc != default)
            {
                existing.EndAtUtc = session.EndAtUtc;
            }

            if (session.SessionKey is not null)
            {
                existing.SessionKey = session.SessionKey;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}