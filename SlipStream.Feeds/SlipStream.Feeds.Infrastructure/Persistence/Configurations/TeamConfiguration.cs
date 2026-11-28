using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Infrastructure.Persistence.Configurations;

public class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("teams");
        builder.HasKey(team => team.Id);
        builder.HasIndex(team => team.Name);
        builder.HasMany(team => team.Drivers).WithOne().HasForeignKey(team => team.TeamId);
    }
}