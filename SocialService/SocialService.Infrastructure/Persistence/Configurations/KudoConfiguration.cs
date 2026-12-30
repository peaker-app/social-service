using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.Kudos;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class KudoConfiguration : EntityConfiguration<Kudo>
{
    public const string PairIndex = "ux_kudos_pair";

    public override void Configure(EntityTypeBuilder<Kudo> builder)
    {
        base.Configure(builder);

        builder.ToTable("kudos");

        builder.Property(kudo => kudo.AscentId).HasColumnName("ascent_id").IsRequired();
        builder.Property(kudo => kudo.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(kudo => kudo.GivenAtUtc).HasColumnName("given_at_utc").IsRequired();

        builder.HasIndex(kudo => new { kudo.AscentId, kudo.UserId }, PairIndex).IsUnique();
        builder.HasIndex(kudo => kudo.UserId, "ix_kudos_user");
    }
}
