using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.FeedAscents;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class FeedAscentConfiguration : EntityConfiguration<FeedAscent>
{
    private const string ListableFilter =
        "NOT is_deleted AND moderation_status = 'Visible' AND visibility <> 'Private' AND registered_at_utc IS NOT NULL";

    private const string NotPrivateFilter =
        "NOT is_deleted AND moderation_status = 'Visible' AND visibility <> 'Private'";

    private const string LiveFilter = "NOT is_deleted";

    private const string PublicFilter =
        "NOT is_deleted AND moderation_status = 'Visible' AND visibility = 'Public'";

    public override void Configure(EntityTypeBuilder<FeedAscent> builder)
    {
        base.Configure(builder);

        builder.ToTable("feed_ascents");

        builder.Property(ascent => ascent.Id).HasColumnName("ascent_id");
        builder.Property(ascent => ascent.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(ascent => ascent.PeakId).HasColumnName("peak_id").IsRequired();
        builder.Property(ascent => ascent.PeakName).HasColumnName("peak_name").HasMaxLength(200);
        builder.Property(ascent => ascent.PeakAltitudeMeters).HasColumnName("peak_altitude_m");
        builder.Property(ascent => ascent.AscentDate).HasColumnName("ascent_date").IsRequired();
        builder.Property(ascent => ascent.RegisteredAtUtc).HasColumnName("registered_at_utc");
        builder.Property(ascent => ascent.IsDeleted).HasColumnName("is_deleted").IsRequired();
        builder.Property(ascent => ascent.LastEventAtUtc).HasColumnName("last_event_at_utc").IsRequired();

        ConfigureStatuses(builder);
        ConfigureIndexes(builder);
        ConfigureCompanions(builder);
    }

    private static void ConfigureCompanions(EntityTypeBuilder<FeedAscent> builder)
    {
        builder.HasMany(ascent => ascent.Companions)
            .WithOne()
            .HasForeignKey(companion => companion.AscentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(ascent => ascent.Companions)
            .HasField("_companions")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }

    private static void ConfigureStatuses(EntityTypeBuilder<FeedAscent> builder)
    {
        builder.Property(ascent => ascent.Visibility)
            .HasColumnName("visibility")
            .HasMaxLength(20)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(ascent => ascent.ModerationStatus)
            .HasColumnName("moderation_status")
            .HasMaxLength(20)
            .HasConversion<string>()
            .HasDefaultValue(FeedModerationStatus.Visible)
            .IsRequired();
    }

    private static void ConfigureIndexes(EntityTypeBuilder<FeedAscent> builder)
    {
        builder.HasIndex(ascent => new { ascent.UserId, ascent.RegisteredAtUtc, ascent.Id }, "ix_feed_ascents_user_registered")
            .IsDescending(false, true, true)
            .HasFilter(ListableFilter);
        builder.HasIndex(ascent => new { ascent.UserId, ascent.PeakId }, "ix_feed_ascents_public_peak")
            .HasFilter(PublicFilter);
        builder.HasIndex(ascent => new { ascent.UserId, ascent.PeakId }, "ix_feed_ascents_user_peak")
            .HasFilter(NotPrivateFilter);
        builder.HasIndex(ascent => ascent.PeakId, "ix_feed_ascents_peak");
        builder.HasIndex(ascent => new { ascent.PeakId, ascent.AscentDate }, "ix_feed_ascents_peak_public_date")
            .IsDescending(false, true)
            .IncludeProperties(ascent => ascent.UserId)
            .HasFilter(PublicFilter);
        builder.HasIndex(ascent => new { ascent.UserId, ascent.AscentDate }, "ix_feed_ascents_user_date")
            .IsDescending(false, true)
            .IncludeProperties(ascent => ascent.PeakId)
            .HasFilter(LiveFilter);
    }
}
