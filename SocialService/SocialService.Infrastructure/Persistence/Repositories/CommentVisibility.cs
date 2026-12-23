using System.Linq.Expressions;
using SocialService.Domain.Comments;
using SocialService.Domain.Profiles;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal static class CommentVisibility
{
    public static Expression<Func<Comment, bool>> ShownTo(SocialDbContext context, Guid? viewerId) =>
        comment =>
            (comment.ModerationStatus == CommentModerationStatus.Visible || comment.AuthorId == viewerId)
            && (comment.AuthorId == viewerId || !context.Profiles.Any(profile =>
                profile.Id == comment.AuthorId && profile.ModerationStatus == ProfileModerationStatus.Hidden))
            && !context.Blocks.Any(block =>
                (block.BlockerId == comment.AuthorId && block.BlockedId == viewerId)
                || (block.BlockerId == viewerId && block.BlockedId == comment.AuthorId))
            && !context.FeedAscents.Any(ascent => ascent.Id == comment.AscentId
                && context.Blocks.Any(block =>
                    (block.BlockerId == ascent.UserId && block.BlockedId == comment.AuthorId)
                    || (block.BlockerId == comment.AuthorId && block.BlockedId == ascent.UserId)));
}
