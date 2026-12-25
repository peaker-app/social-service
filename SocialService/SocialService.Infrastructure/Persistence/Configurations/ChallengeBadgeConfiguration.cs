using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.Challenges;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class ChallengeBadgeConfiguration : EntityConfiguration<ChallengeBadge>
{
    public override void Configure(EntityTypeBuilder<ChallengeBadge> builder)
    {
        base.Configure(builder);

        builder.ToTable("challenge_badges");

        builder.Property(badge => badge.ChallengeId).HasColumnName("challenge_id").IsRequired();
        builder.Property(badge => badge.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(badge => badge.EarnedAtUtc).HasColumnName("earned_at_utc").IsRequired();

        builder.HasOne<Challenge>().WithMany().HasForeignKey(badge => badge.ChallengeId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(badge => new { badge.ChallengeId, badge.UserId }, "ux_challenge_badges_pair").IsUnique();
        builder.HasIndex(badge => new { badge.UserId, badge.EarnedAtUtc }, "ix_challenge_badges_user").IsDescending(false, true);
    }
}
