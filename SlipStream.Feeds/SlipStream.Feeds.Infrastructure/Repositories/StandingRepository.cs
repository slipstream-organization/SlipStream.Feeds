using Microsoft.EntityFrameworkCore;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Domain.Entities;
using SlipStream.Feeds.Infrastructure.Persistence;

namespace SlipStream.Feeds.Infrastructure.Repositories;

public class StandingRepository : IStandingRepository
{
    private readonly ApplicationDbContext _context;

    public StandingRepository(ApplicationDbContext context)
    {
        _context = context;
    }
    
    public async Task<List<DriverStanding>> GetDriveStandingAsync(int season, CancellationToken cancellationToken)
    {
        return await _context.DriverStandings.ToListAsync(cancellationToken);
    }

    public async Task<List<ConstructorStanding>> GetConstructorStandingAsync(int season, CancellationToken cancellationToken)
    {
        return await _context.ConstructorStandings.ToListAsync(cancellationToken);
    }

    public async Task ReplaceSeasonAsync(
        int season, 
        List<DriverStanding> driverStandings, 
        List<ConstructorStanding> constructorStandings,
        CancellationToken cancellationToken
        )
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        await _context.DriverStandings.Where(ds => ds.Season == season).ExecuteDeleteAsync(cancellationToken);
        await _context.ConstructorStandings.Where(cs => cs.Season == season).ExecuteDeleteAsync(cancellationToken);

        await _context.DriverStandings.AddRangeAsync(driverStandings, cancellationToken);
        await _context.ConstructorStandings.AddRangeAsync(constructorStandings, cancellationToken);

        await _context.SaveChangesAsync();

        await transaction.CommitAsync(cancellationToken);
    }
}