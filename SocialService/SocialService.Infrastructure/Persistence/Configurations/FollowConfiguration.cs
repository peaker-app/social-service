using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.Follows;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class FollowConfiguration : EntityConfiguration<Follow>
{
    private const string AcceptedFilter = "status = 'Accepted'";
    private const string PendingFilter = "status = 'Pending'";

    public override void Configure(EntityTypeBuilder<Follow> builder)
    {
        base.Configure(builder);

        builder.ToTable("follows", table =>
            table.HasCheckConstraint("ck_follows_not_self", "follower_id <> followee_id"));

        builder.Property(follow => follow.FollowerId).HasColumnName("follower_id").IsRequired();
        builder.Property(follow => follow.FolloweeId).HasColumnName("followee_id").IsRequired();
        builder.Property(follow => follow.Status)
            .HasColumnName("status")
            .HasMaxLength(20)
            .HasConversion<string>()
            .IsRequired();
        builder.Property(follow => follow.RequestedAtUtc).HasColumnName("requested_at_utc").IsRequired();
        builder.Property(follow => follow.AcceptedAtUtc).HasColumnName("accepted_at_utc");

        ConfigureIndexes(builder);
    }

    private static void ConfigureIndexes(EntityTypeBuilder<Follow> builder)
    {
        builder.HasIndex(follow => new { follow.FollowerId, follow.FolloweeId }, FollowConcurrencyInterceptor.FollowPairIndex)
            .IsUnique();
        builder.HasIndex(follow => new { follow.FolloweeId, follow.AcceptedAtUtc }, "ix_follows_followee_accepted")
            .IsDescending(false, true)
            .HasFilter(AcceptedFilter);
        builder.HasIndex(follow => new { follow.FolloweeId, follow.RequestedAtUtc }, "ix_follows_followee_pending")
            .IsDescending(false, true)
            .HasFilter(PendingFilter);
        builder.HasIndex(follow => new { follow.FollowerId, follow.AcceptedAtUtc }, "ix_follows_follower_accepted")
            .IsDescending(false, true)
            .HasFilter(AcceptedFilter);
        builder.HasIndex(follow => follow.FollowerId, "ix_follows_follower_pending")
            .HasFilter(PendingFilter);
    }
}
