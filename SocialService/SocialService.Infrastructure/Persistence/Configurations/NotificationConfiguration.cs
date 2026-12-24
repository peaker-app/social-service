using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.Notifications;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class NotificationConfiguration : EntityConfiguration<Notification>
{
    public override void Configure(EntityTypeBuilder<Notification> builder)
    {
        base.Configure(builder);

        builder.ToTable("notifications");

        builder.Property(notification => notification.RecipientId).HasColumnName("recipient_id").IsRequired();
        builder.Property(notification => notification.Type).HasColumnName("type").HasMaxLength(30).HasConversion<string>().IsRequired();
        builder.Property(notification => notification.ActorId).HasColumnName("actor_id");
        builder.Property(notification => notification.SubjectType)
            .HasColumnName("subject_type")
            .HasMaxLength(30)
            .HasConversion<string>()
            .IsRequired();
        builder.Property(notification => notification.SubjectId).HasColumnName("subject_id").IsRequired();
        builder.Property(notification => notification.Payload).HasColumnName("payload").HasColumnType("jsonb").IsRequired();
        builder.Property(notification => notification.ReadAtUtc).HasColumnName("read_at_utc");

        builder.HasIndex(notification => new { notification.RecipientId, notification.Id }, "ix_notifications_recipient")
            .IsDescending(false, true);
        builder.HasIndex(notification => notification.RecipientId, "ix_notifications_unread")
            .HasFilter("read_at_utc IS NULL");
        builder.HasIndex(notification => notification.ActorId, "ix_notifications_actor")
            .HasFilter("actor_id IS NOT NULL");
    }
}
