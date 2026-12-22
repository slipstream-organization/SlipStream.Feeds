using Microsoft.EntityFrameworkCore;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Infrastructure.Persistence;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Driver> Drivers { get; set; }
    public DbSet<Team> Teams { get; set; }
    public DbSet<DriverStanding> DriverStandings { get; set; }
    public DbSet<ConstructorStanding> ConstructorStandings { get; set; }
    public DbSet<Race> Races { get; set; }
    public DbSet<RaceSession> Sessions { get; set; }
    public DbSet<RaceResult> RaceResults { get; set; }
    public DbSet<QualifyingResult> QualifyingResults { get; set; }
    public DbSet<Season> Seasons { get; set; }
    public DbSet<RaceReport> RaceReports { get; set; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}