using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.Clubs;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class ClubConfiguration : EntityConfiguration<Club>
{
    public const string SlugIndex = "ux_clubs_slug";

    public const string FoldedNameIndex = "ux_clubs_folded_name";

    private const int EnumLength = 20;

    public override void Configure(EntityTypeBuilder<Club> builder)
    {
        base.Configure(builder);

        builder.ToTable("clubs");

        builder.Property(club => club.Name).HasColumnName("name").HasMaxLength(Club.MaxNameLength).IsRequired();
        builder.Property(club => club.Slug).HasColumnName("slug").HasMaxLength(ClubSlug.MaxLength).IsRequired();
        builder.Property(club => club.Description).HasColumnName("description").HasMaxLength(Club.MaxDescriptionLength);
        builder.Property(club => club.AvatarPublicId).HasColumnName("avatar_public_id").HasMaxLength(ClubAvatarConstraints.MaxPublicIdLength);
        builder.Property(club => club.Visibility).HasColumnName("visibility").HasConversion<string>().HasMaxLength(EnumLength).IsRequired();
        builder.Property(club => club.JoinPolicy).HasColumnName("join_policy").HasConversion<string>().HasMaxLength(EnumLength).IsRequired();
        builder.Property(club => club.CreatedByUserId).HasColumnName("created_by_user_id").IsRequired();
        builder.Property(club => club.ModerationStatus)
            .HasColumnName("moderation_status").HasConversion<string>().HasMaxLength(EnumLength).IsRequired();

        builder.HasMany(club => club.Memberships)
            .WithOne()
            .HasForeignKey(membership => membership.ClubId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(club => club.Memberships).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(club => club.Slug, SlugIndex).IsUnique();
        builder.HasIndex(club => club.CreatedByUserId, "ix_clubs_created_by");
    }
}
