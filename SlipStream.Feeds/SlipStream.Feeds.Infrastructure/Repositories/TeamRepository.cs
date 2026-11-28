using Microsoft.EntityFrameworkCore;
using SlipStream.Feeds.Core.Contracts;
using SlipStream.Feeds.Domain.Entities;
using SlipStream.Feeds.Infrastructure.Persistence;

namespace SlipStream.Feeds.Infrastructure.Repositories;

public class TeamRepository : ITeamRepository
{
    private readonly ApplicationDbContext _context;

    public TeamRepository(ApplicationDbContext context)
    {
        _context = context;
    }
    
    public async Task<List<Team>> GetTeamsAsync(CancellationToken cancellationToken)
    {
        return await _context.Teams.ToListAsync(cancellationToken);
    }

    public async Task SaveChanges(List<Team> teams, CancellationToken cancellationToken)
    {
        var ids = teams.Select(team => team.Id);

        var existing = await _context.Teams
            .Where(team => ids.Contains(team.Id))
            .ToDictionaryAsync(team => team.Id, cancellationToken);

        foreach (var team in teams)
        {
            if (existing.TryGetValue(team.Id, out var current))
            {
                current.Update(team);
            }
            else
            {
                _context.Teams.Add(team);
            }
        }
        await _context.SaveChangesAsync(cancellationToken);
    }
}