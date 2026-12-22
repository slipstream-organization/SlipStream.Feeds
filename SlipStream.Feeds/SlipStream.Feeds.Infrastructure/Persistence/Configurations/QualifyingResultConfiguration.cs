using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Infrastructure.Persistence.Configurations;

public class QualifyingResultConfiguration : IEntityTypeConfiguration<QualifyingResult>
{
    public void Configure(EntityTypeBuilder<QualifyingResult> builder)
    {
        builder.ToTable("qualifying_results");
        builder.HasKey(qr => qr.Id);
        builder.HasIndex(qr => new { qr.RaceId, qr.Kind, qr.DriverId }).IsUnique();
        builder.HasOne<Race>().WithMany().HasForeignKey(qr => qr.RaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Driver>().WithMany().HasForeignKey(qr => qr.DriverId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Team>().WithMany().HasForeignKey(qr => qr.TeamId).OnDelete(DeleteBehavior.Restrict);
    }
}
