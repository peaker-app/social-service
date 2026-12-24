using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.Suggestions;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class SuggestionOptOutConfiguration : EntityConfiguration<SuggestionOptOut>
{
    public override void Configure(EntityTypeBuilder<SuggestionOptOut> builder)
    {
        base.Configure(builder);

        builder.ToTable("suggestion_opt_outs");

        builder.Property(optOut => optOut.Id).HasColumnName("user_id");
        builder.Property(optOut => optOut.OptedOutAtUtc).HasColumnName("opted_out_at_utc").IsRequired();
    }
}
