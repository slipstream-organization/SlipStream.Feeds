using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Infrastructure.Persistence.Configurations;

public class RaceConfiguration : IEntityTypeConfiguration<Race>
{
    public void Configure(EntityTypeBuilder<Race> builder)
    {
        builder.ToTable("races");
        builder.HasKey(r => r.Id);
        builder.HasIndex(r => new {r.Slug, r.Season}).IsUnique();
        builder.HasMany(s => s.Sessions).WithOne(s => s.Race).OnDelete(DeleteBehavior.Cascade);
    }
}