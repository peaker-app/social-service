using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.FeedAscents;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class FeedAscentCompanionConfiguration : IEntityTypeConfiguration<FeedAscentCompanion>
{
    public void Configure(EntityTypeBuilder<FeedAscentCompanion> builder)
    {
        builder.ToTable("feed_ascent_companions");

        builder.HasKey(companion => new { companion.AscentId, companion.UserId });

        builder.Property(companion => companion.AscentId).HasColumnName("ascent_id").ValueGeneratedNever();
        builder.Property(companion => companion.UserId).HasColumnName("user_id").ValueGeneratedNever();

        builder.HasIndex(companion => new { companion.UserId, companion.AscentId }, "ix_feed_ascent_companions_user");
    }
}
