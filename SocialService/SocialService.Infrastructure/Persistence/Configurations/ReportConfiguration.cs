using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.Moderation;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class ReportConfiguration : EntityConfiguration<Report>
{
    private const int EnumLength = 20;

    public override void Configure(EntityTypeBuilder<Report> builder)
    {
        base.Configure(builder);

        builder.ToTable("reports");

        ConfigureTarget(builder);
        ConfigureOrigin(builder);
        ConfigureWorkflow(builder);
        ConfigureIndexes(builder);
    }

    private static void ConfigureTarget(EntityTypeBuilder<Report> builder)
    {
        builder.Property(report => report.TargetType).HasColumnName("target_type").HasMaxLength(EnumLength).HasConversion<string>();
        builder.Property(report => report.TargetId).HasColumnName("target_id");
        builder.Property(report => report.TargetAscentId).HasColumnName("target_ascent_id");
        builder.Property(report => report.TargetOwnerId).HasColumnName("target_owner_id");
        builder.Property(report => report.ContentUrl).HasColumnName("content_url").HasMaxLength(500);
    }

    private static void ConfigureOrigin(EntityTypeBuilder<Report> builder)
    {
        builder.Property(report => report.Source).HasColumnName("source").HasMaxLength(EnumLength).HasConversion<string>().IsRequired();
        builder.Property(report => report.ReporterId).HasColumnName("reporter_id");
        builder.Property(report => report.NotifierName).HasColumnName("notifier_name").HasMaxLength(120);
        builder.Property(report => report.NotifierEmail).HasColumnName("notifier_email").HasMaxLength(320);
        builder.Property(report => report.NotifierLocale).HasColumnName("notifier_locale").HasMaxLength(10);
        builder.Property(report => report.Reason).HasColumnName("reason").HasMaxLength(30).HasConversion<string>().IsRequired();
        builder.Property(report => report.Details).HasColumnName("details").HasMaxLength(Report.MaxExplanationLength);
    }

    private static void ConfigureWorkflow(EntityTypeBuilder<Report> builder)
    {
        builder.Property(report => report.Status).HasColumnName("status").HasMaxLength(EnumLength).HasConversion<string>().IsRequired();
        builder.Property(report => report.Resolution).HasColumnName("resolution").HasMaxLength(EnumLength).HasConversion<string>();
        builder.Property(report => report.AssignedTo).HasColumnName("assigned_to");
        builder.Property(report => report.ResolvedAtUtc).HasColumnName("resolved_at_utc");
    }

    private static void ConfigureIndexes(EntityTypeBuilder<Report> builder)
    {
        builder.HasIndex(
                report => new { report.ReporterId, report.TargetType, report.TargetId },
                PairConcurrencyInterceptor.ReportPairIndex)
            .IsUnique()
            .HasFilter("reporter_id IS NOT NULL");
        builder.HasIndex(report => new { report.ReporterId, report.CreatedAtUtc }, "ix_reports_reporter_created")
            .HasFilter("reporter_id IS NOT NULL");
        builder.HasIndex(report => new { report.Status, report.CreatedAtUtc, report.Id }, "ix_reports_status_created");
        builder.HasIndex(report => report.ResolvedAtUtc, "ix_reports_notifier_resolved")
            .HasFilter("notifier_email IS NOT NULL");
    }
}
