using Microsoft.EntityFrameworkCore;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Domain.Entities;
using SlipStream.Feeds.Infrastructure.Persistence;

namespace SlipStream.Feeds.Infrastructure.Repositories;

public class SeasonRepository : ISeasonRepository
{
    private readonly ApplicationDbContext _context;

    public SeasonRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Season?> GetLatest(CancellationToken cancellationToken)
    {
        return await _context.Seasons
            .AsNoTracking()
            .OrderByDescending(s => s.Year)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task Upsert(Season season, CancellationToken cancellationToken)
    {
        var existing = await _context.Seasons.FirstOrDefaultAsync(s => s.Year == season.Year, cancellationToken);

        if (existing is null)
        {
            _context.Seasons.Add(season);
        }
        else
        {
            existing.Rounds = season.Rounds;
            existing.RacePoints = season.RacePoints;
            existing.SprintPoints = season.SprintPoints;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
