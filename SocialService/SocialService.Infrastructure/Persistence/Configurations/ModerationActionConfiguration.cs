using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.Moderation;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class ModerationActionConfiguration : EntityConfiguration<ModerationAction>
{
    public const string TableName = "moderation_actions";

    public override void Configure(EntityTypeBuilder<ModerationAction> builder)
    {
        base.Configure(builder);

        builder.ToTable(TableName);

        builder.Property(action => action.Action).HasColumnName("action").HasMaxLength(20).HasConversion<string>().IsRequired();
        builder.Property(action => action.TargetType).HasColumnName("target_type").HasMaxLength(20).HasConversion<string>().IsRequired();
        builder.Property(action => action.TargetId).HasColumnName("target_id").IsRequired();
        builder.Property(action => action.TargetOwnerId).HasColumnName("target_owner_id").IsRequired();
        builder.Property(action => action.Reason).HasColumnName("reason").HasMaxLength(30).HasConversion<string>().IsRequired();
        builder.Property(action => action.Statement)
            .HasColumnName("statement")
            .HasMaxLength(ModerationAction.MaxStatementLength)
            .IsRequired();
        builder.Property(action => action.ActorId).HasColumnName("actor_id").IsRequired();
        builder.Property(action => action.ReportId).HasColumnName("report_id");
        builder.Property(action => action.OccurredAtUtc).HasColumnName("occurred_at_utc").IsRequired();

        builder.HasIndex(action => new { action.OccurredAtUtc, action.Id }, "ix_moderation_actions_occurred")
            .IsDescending(true, true);
        builder.HasIndex(action => new { action.TargetType, action.TargetId }, "ix_moderation_actions_target");
    }
}
