using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlipStream.Feeds.Domain.Entities;

namespace SlipStream.Feeds.Infrastructure.Persistence.Configurations;

public class RaceSessionConfiguration : IEntityTypeConfiguration<RaceSession>
{
    public void Configure(EntityTypeBuilder<RaceSession> builder)
    {
        builder.ToTable("races_sessions");
        builder.HasKey(rs => rs.Id);
        builder.HasIndex(rs => rs.SessionKey).IsUnique();
        builder.HasOne(rs => rs.Race).WithMany(r => r.Sessions);
    }
}