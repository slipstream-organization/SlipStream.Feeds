using Microsoft.EntityFrameworkCore;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Domain.Entities;
using SlipStream.Feeds.Infrastructure.Persistence;

namespace SlipStream.Feeds.Infrastructure.Repositories;

public class DriverRepository : IDriverRepository
{
    private readonly ApplicationDbContext _context;

    public DriverRepository(ApplicationDbContext context)
    {
        _context = context;
    }
    public async Task<List<Driver>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _context.Drivers
            .AsNoTracking().
            ToListAsync(cancellationToken);
    }

    public async Task SaveAsync(List<Driver> drivers, CancellationToken cancellationToken)
    {
        var ids = drivers.Select(driver => driver.Id);

        var existing = await _context.Drivers
            .Where(driver => ids.Contains(driver.Id))
            .ToDictionaryAsync(driver => driver.Id, cancellationToken);

        foreach (var driver in drivers)
        {
            if (existing.TryGetValue(driver.Id, out var current))
            {
                current.Update(driver);
            }
            else
            {
                await _context.AddAsync(driver, cancellationToken);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}