using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Infrastructure.Persistence.Configurations;

public class DriverStandingConfiguration : IEntityTypeConfiguration<DriverStanding>
{
    public void Configure(EntityTypeBuilder<DriverStanding> builder)
    {
        builder.ToTable("driver_standings");
        builder.HasKey(ds => ds.Id);
        builder.HasOne<Driver>().WithMany().HasForeignKey(d => d.DriverId);
        builder.Ignore(ds => ds.TeamId);
    }
}
