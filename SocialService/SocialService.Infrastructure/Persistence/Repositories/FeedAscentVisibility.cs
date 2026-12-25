using System.Linq.Expressions;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal static class FeedAscentVisibility
{
    public static Expression<Func<FeedAscent, bool>> VisibleTo(SocialDbContext context, Guid? viewerId) =>
        ascent => ascent.UserId == viewerId
            || (!context.Blocks.Any(block =>
                    (block.BlockerId == ascent.UserId && block.BlockedId == viewerId)
                    || (block.BlockerId == viewerId && block.BlockedId == ascent.UserId))
                && context.Profiles.Any(profile =>
                    profile.Id == ascent.UserId
                    && profile.ModerationStatus != ProfileModerationStatus.Hidden
                    && ((ascent.Visibility == FeedVisibility.Public && profile.Visibility == ProfileVisibility.Public)
                        || (ascent.Visibility != FeedVisibility.Private
                            && (ascent.Companions.Any(companion => companion.UserId == viewerId)
                                || context.Follows.Any(follow =>
                                    follow.FollowerId == viewerId
                                    && follow.FolloweeId == ascent.UserId
                                    && follow.Status == FollowStatus.Accepted))))));
}
