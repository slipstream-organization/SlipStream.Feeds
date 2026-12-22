using Microsoft.EntityFrameworkCore;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Domain.Common;
using SlipStream.Feeds.Domain.Entities;
using SlipStream.Feeds.Infrastructure.Persistence;

namespace SlipStream.Feeds.Infrastructure.Repositories;

public class RaceResultRepository : IRaceResultRepository
{
    private readonly ApplicationDbContext _context;

    public RaceResultRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<RaceResult>> GetRaceResults(Guid raceId, CancellationToken cancellationToken)
    {
        return await _context.RaceResults
            .AsNoTracking()
            .Where(rr => rr.RaceId == raceId)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<QualifyingResult>> GetQualifyingResults(Guid raceId, CancellationToken cancellationToken)
    {
        return await _context.QualifyingResults
            .AsNoTracking()
            .Where(qr => qr.RaceId == raceId)
            .ToListAsync(cancellationToken);
    }

    public async Task ReplaceRaceResults(Guid raceId, SessionKind kind, List<RaceResult> results, CancellationToken cancellationToken)
    {
        var existing = await _context.RaceResults
            .Where(rr => rr.RaceId == raceId && rr.Kind == kind)
            .ToListAsync(cancellationToken);

        _context.RaceResults.RemoveRange(existing);
        await _context.RaceResults.AddRangeAsync(results, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task ReplaceQualifyingResults(Guid raceId, SessionKind kind, List<QualifyingResult> results, CancellationToken cancellationToken)
    {
        var existing = await _context.QualifyingResults
            .Where(qr => qr.RaceId == raceId && qr.Kind == kind)
            .ToListAsync(cancellationToken);

        _context.QualifyingResults.RemoveRange(existing);
        await _context.QualifyingResults.AddRangeAsync(results, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<Guid>> GetRaceIdsWithResults(int season, CancellationToken cancellationToken)
    {
        return await GetRaceIdsWithKind(season, SessionKind.RACE, cancellationToken);
    }

    public async Task<List<RaceResult>> GetFirstResults(int season, SessionKind kind, CancellationToken cancellationToken)
    {
        var raceIds = await GetRaceIdsWithKind(season, kind, cancellationToken);

        var firstRace = await _context.Races
            .Where(r => raceIds.Contains(r.Id))
            .OrderBy(r => r.Round)
            .FirstOrDefaultAsync(cancellationToken);

        if (firstRace is null)
        {
            return new List<RaceResult>();
        }

        return await _context.RaceResults
            .AsNoTracking()
            .Where(rr => rr.RaceId == firstRace.Id && rr.Kind == kind)
            .ToListAsync(cancellationToken);
    }

    private async Task<List<Guid>> GetRaceIdsWithKind(int season, SessionKind kind, CancellationToken cancellationToken)
    {
        var raceIds = await _context.Races
            .Where(r => r.Season == season && !r.IsTesting)
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        return await _context.RaceResults
            .Where(rr => rr.Kind == kind && raceIds.Contains(rr.RaceId))
            .Select(rr => rr.RaceId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
