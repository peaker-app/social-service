using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.Profiles;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class SocialProfileConfiguration : EntityConfiguration<SocialProfile>
{
    public override void Configure(EntityTypeBuilder<SocialProfile> builder)
    {
        base.Configure(builder);

        builder.ToTable("profile_directory");

        builder.Property(profile => profile.Id).HasColumnName("user_id");

        builder.Property(profile => profile.Visibility)
            .HasColumnName("visibility")
            .HasMaxLength(20)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(profile => profile.ModerationStatus)
            .HasColumnName("moderation_status")
            .HasMaxLength(20)
            .HasConversion<string>()
            .HasDefaultValue(ProfileModerationStatus.Visible)
            .IsRequired();

        builder.Property(profile => profile.LastEventAtUtc).HasColumnName("last_event_at_utc").IsRequired();

        builder.Property(profile => profile.CountryCode).HasColumnName("country_code").HasMaxLength(2).IsFixedLength();
        builder.Property(profile => profile.DisplayName).HasColumnName("display_name").HasMaxLength(60);
        builder.HasIndex(profile => profile.CountryCode, "ix_profile_directory_country").HasFilter("country_code IS NOT NULL");
    }
}
