using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.Challenges;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class ChallengeConfiguration : EntityConfiguration<Challenge>
{
    public override void Configure(EntityTypeBuilder<Challenge> builder)
    {
        base.Configure(builder);

        builder.ToTable("challenges", table =>
        {
            table.HasCheckConstraint("ck_challenges_month", "month BETWEEN 1 AND 12");
            table.HasCheckConstraint("ck_challenges_target", $"target BETWEEN {Challenge.MinTarget} AND {Challenge.MaxTarget}");
        });

        builder.Property(challenge => challenge.Year).HasColumnName("year").IsRequired();
        builder.Property(challenge => challenge.Month).HasColumnName("month").IsRequired();
        builder.Property(challenge => challenge.StartsOn).HasColumnName("starts_on").IsRequired();
        builder.Property(challenge => challenge.EndsOn).HasColumnName("ends_on").IsRequired();
        builder.Property(challenge => challenge.Kind).HasColumnName("kind").HasMaxLength(30).HasConversion<string>().IsRequired();
        builder.Property(challenge => challenge.Target).HasColumnName("target").IsRequired();
        builder.Property(challenge => challenge.MinAltitude).HasColumnName("min_altitude_m");
        builder.Property(challenge => challenge.Status).HasColumnName("status").HasMaxLength(20).HasConversion<string>().IsRequired();
        builder.Property(challenge => challenge.PublishedBy).HasColumnName("published_by").IsRequired();
        builder.Property(challenge => challenge.PublishedAtUtc).HasColumnName("published_at_utc").IsRequired();

        builder.Ignore(challenge => challenge.Goal);

        builder.HasIndex(challenge => new { challenge.Year, challenge.Month }, "ix_challenges_month");
        builder.HasIndex(challenge => challenge.StartsOn, "ix_challenges_starts_on");
    }
}
