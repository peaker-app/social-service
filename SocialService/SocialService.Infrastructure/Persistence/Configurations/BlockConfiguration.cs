using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.Blocks;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class BlockConfiguration : EntityConfiguration<Block>
{
    public override void Configure(EntityTypeBuilder<Block> builder)
    {
        base.Configure(builder);

        builder.ToTable("blocks", table =>
            table.HasCheckConstraint("ck_blocks_not_self", "blocker_id <> blocked_id"));

        builder.Property(block => block.BlockerId).HasColumnName("blocker_id").IsRequired();
        builder.Property(block => block.BlockedId).HasColumnName("blocked_id").IsRequired();
        builder.Property(block => block.BlockedAtUtc).HasColumnName("blocked_at_utc").IsRequired();

        builder.HasIndex(block => new { block.BlockerId, block.BlockedId }, PairConcurrencyInterceptor.BlockPairIndex)
            .IsUnique();
        builder.HasIndex(block => block.BlockedId, "ix_blocks_blocked");
    }
}
