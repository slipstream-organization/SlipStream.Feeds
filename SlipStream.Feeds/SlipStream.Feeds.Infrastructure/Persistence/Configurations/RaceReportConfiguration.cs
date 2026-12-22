using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Infrastructure.Persistence.Configurations;

public class RaceReportConfiguration : IEntityTypeConfiguration<RaceReport>
{
    public void Configure(EntityTypeBuilder<RaceReport> builder)
    {
        builder.ToTable("race_reports");
        builder.HasKey(rr => rr.RaceId);
        builder.Property(rr => rr.RaceId).ValueGeneratedNever();
        builder.Property(rr => rr.Data).HasColumnType("jsonb");
        builder.HasOne<Race>().WithOne().HasForeignKey<RaceReport>(rr => rr.RaceId).OnDelete(DeleteBehavior.Cascade);
    }
}
