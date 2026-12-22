using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Infrastructure.Persistence.Configurations;

public class RaceResultConfiguration : IEntityTypeConfiguration<RaceResult>
{
    public void Configure(EntityTypeBuilder<RaceResult> builder)
    {
        builder.ToTable("race_results");
        builder.HasKey(rr => rr.Id);
        builder.HasIndex(rr => new { rr.RaceId, rr.Kind, rr.DriverId }).IsUnique();
        builder.HasOne<Race>().WithMany().HasForeignKey(rr => rr.RaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Driver>().WithMany().HasForeignKey(rr => rr.DriverId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Team>().WithMany().HasForeignKey(rr => rr.TeamId).OnDelete(DeleteBehavior.Restrict);
    }
}
