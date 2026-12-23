using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialService.Domain.Comments;

namespace SocialService.Infrastructure.Persistence.Configurations;

internal sealed class CommentConfiguration : EntityConfiguration<Comment>
{
    public override void Configure(EntityTypeBuilder<Comment> builder)
    {
        base.Configure(builder);

        builder.ToTable("comments");

        builder.Property(comment => comment.AscentId).HasColumnName("ascent_id").IsRequired();
        builder.Property(comment => comment.AuthorId).HasColumnName("author_id").IsRequired();
        builder.Property(comment => comment.Body)
            .HasColumnName("body")
            .HasMaxLength(Comment.MaxBodyLength)
            .IsRequired();
        builder.Property(comment => comment.EditedAtUtc).HasColumnName("edited_at_utc");
        builder.Property(comment => comment.ModerationStatus)
            .HasColumnName("moderation_status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Ignore(comment => comment.IsHidden);

        builder.HasIndex(comment => new { comment.AscentId, comment.CreatedAtUtc, comment.Id }, "ix_comments_ascent");
        builder.HasIndex(comment => comment.AuthorId, "ix_comments_author");
    }
}
