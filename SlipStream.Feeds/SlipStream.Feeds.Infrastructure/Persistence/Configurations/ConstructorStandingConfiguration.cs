using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Infrastructure.Persistence.Configurations;

public class ConstructorStandingConfiguration : IEntityTypeConfiguration<ConstructorStanding>
{
    public void Configure(EntityTypeBuilder<ConstructorStanding> builder)
    {
        builder.ToTable("constructor_standings");
        builder.HasKey(cs => cs.Id); 
        builder.HasOne<Team>().WithMany().HasForeignKey(c => c.TeamId);
    }
}