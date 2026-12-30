using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.Suggestions;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class SuggestionDismissalConfiguration : EntityConfiguration<SuggestionDismissal>
{
    public override void Configure(EntityTypeBuilder<SuggestionDismissal> builder)
    {
        base.Configure(builder);

        builder.ToTable("suggestion_dismissals");

        builder.Property(dismissal => dismissal.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(dismissal => dismissal.DismissedUserId).HasColumnName("dismissed_user_id").IsRequired();
        builder.Property(dismissal => dismissal.DismissedAtUtc).HasColumnName("dismissed_at_utc").IsRequired();

        builder.HasIndex(dismissal => new { dismissal.UserId, dismissal.DismissedUserId }, "ux_suggestion_dismissals_pair").IsUnique();
        builder.HasIndex(dismissal => dismissal.DismissedUserId, "ix_suggestion_dismissals_dismissed");
    }
}
