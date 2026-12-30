using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.PushDevices;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class PushDeviceConfiguration : EntityConfiguration<PushDevice>
{
    public override void Configure(EntityTypeBuilder<PushDevice> builder)
    {
        base.Configure(builder);

        builder.ToTable("push_devices");

        builder.Property(device => device.InstallationId).HasColumnName("installation_id").IsRequired();
        builder.Property(device => device.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(device => device.Token).HasColumnName("token").HasMaxLength(PushDevice.MaxTokenLength).IsRequired();
        builder.Property(device => device.Platform).HasColumnName("platform").HasMaxLength(20).HasConversion<string>().IsRequired();
        builder.Property(device => device.Locale).HasColumnName("locale").HasMaxLength(PushDevice.MaxLocaleLength).IsRequired();

        builder.HasIndex(device => device.InstallationId, "ux_push_devices_installation").IsUnique();
        builder.HasIndex(device => device.Token, "ux_push_devices_token").IsUnique();
        builder.HasIndex(device => device.UserId, "ix_push_devices_user");
    }
}
