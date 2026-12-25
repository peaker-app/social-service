using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.Clubs;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class ClubMembershipConfiguration : EntityConfiguration<ClubMembership>
{
    public const string PairIndex = "ux_club_memberships_pair";

    public const string OwnerIndex = "ux_club_memberships_owner";

    private const int EnumLength = 20;

    public override void Configure(EntityTypeBuilder<ClubMembership> builder)
    {
        base.Configure(builder);

        builder.ToTable("club_memberships");

        builder.Property(membership => membership.ClubId).HasColumnName("club_id").IsRequired();
        builder.Property(membership => membership.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(membership => membership.Role).HasColumnName("role").HasConversion<string>().HasMaxLength(EnumLength).IsRequired();
        builder.Property(membership => membership.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(EnumLength).IsRequired();
        builder.Property(membership => membership.JoinedAtUtc).HasColumnName("joined_at_utc");
        builder.Property(membership => membership.ShowInRanking).HasColumnName("show_in_ranking").IsRequired();

        builder.HasIndex(membership => new { membership.ClubId, membership.UserId }, PairIndex).IsUnique();
        builder.HasIndex(membership => membership.UserId, "ix_club_memberships_user");
    }
}
