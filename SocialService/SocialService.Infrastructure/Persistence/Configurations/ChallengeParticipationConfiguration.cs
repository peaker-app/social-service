using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.Challenges;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class ChallengeParticipationConfiguration : EntityConfiguration<ChallengeParticipation>
{
    public const string PairIndex = "ux_challenge_participants_pair";

    public override void Configure(EntityTypeBuilder<ChallengeParticipation> builder)
    {
        base.Configure(builder);

        builder.ToTable("challenge_participants");

        builder.Property(participation => participation.ChallengeId).HasColumnName("challenge_id").IsRequired();
        builder.Property(participation => participation.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(participation => participation.JoinedOn).HasColumnName("joined_on").IsRequired();
        builder.Property(participation => participation.JoinedAtUtc).HasColumnName("joined_at_utc").IsRequired();

        builder.HasOne<Challenge>().WithMany().HasForeignKey(participation => participation.ChallengeId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(participation => new { participation.ChallengeId, participation.UserId }, PairIndex).IsUnique();
        builder.HasIndex(participation => new { participation.UserId, participation.ChallengeId }, "ix_challenge_participants_user");
    }
}
