using Microsoft.EntityFrameworkCore;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Domain.Entities;
using SlipStream.Feeds.Infrastructure.Persistence;

namespace SlipStream.Feeds.Infrastructure.Repositories;

public class RaceReportRepository : IRaceReportRepository
{
    private readonly ApplicationDbContext _context;

    public RaceReportRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<RaceReport?> GetRaceReport(Guid raceId, CancellationToken cancellationToken)
    {
        return await _context.RaceReports
            .AsNoTracking()
            .FirstOrDefaultAsync(rr => rr.RaceId == raceId, cancellationToken);
    }

    public async Task<List<Guid>> GetRaceIdsWithReports(int season, CancellationToken cancellationToken)
    {
        var raceIds = await _context.Races
            .Where(r => r.Season == season)
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        return await _context.RaceReports
            .Where(rr => raceIds.Contains(rr.RaceId))
            .Select(rr => rr.RaceId)
            .ToListAsync(cancellationToken);
    }

    public async Task Upsert(RaceReport report, CancellationToken cancellationToken)
    {
        var existing = await _context.RaceReports.FirstOrDefaultAsync(rr => rr.RaceId == report.RaceId, cancellationToken);

        if (existing is null)
        {
            _context.RaceReports.Add(report);
        }
        else
        {
            existing.Laps = report.Laps;
            existing.Data = report.Data;
            existing.UpdatedAt = report.UpdatedAt;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
