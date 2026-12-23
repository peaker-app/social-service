using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Application.Feed.GetFeed;
using SocialService.Domain.Comments;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class FeedReader(SocialDbContext context) : IFeedReader
{
    public async Task<IReadOnlyList<FeedItemResponse>> ListAsync(FeedPageRequest request, CancellationToken cancellationToken)
    {
        Expression<Func<Comment, bool>> shown = CommentVisibility.ShownTo(context, request.ViewerId);

        return await After(ListableFor(request.ViewerId), request.After)
            .OrderByDescending(ascent => ascent.RegisteredAtUtc)
            .ThenByDescending(ascent => ascent.Id)
            .Take(request.Take)
            .Select(ascent => new FeedItemResponse(
                ascent.Id,
                ascent.UserId,
                ascent.PeakId,
                ascent.PeakName!,
                ascent.PeakAltitudeMeters ?? 0,
                ascent.AscentDate,
                ascent.Visibility.ToString(),
                ascent.RegisteredAtUtc!.Value,
                context.Kudos.Count(kudo => kudo.AscentId == ascent.Id),
                context.Comments.Where(comment => comment.AscentId == ascent.Id).Count(shown),
                context.Kudos.Any(kudo => kudo.AscentId == ascent.Id && kudo.UserId == request.ViewerId)))
            .ToListAsync(cancellationToken);
    }

    private IQueryable<FeedAscent> ListableFor(Guid viewerId) =>
        context.FeedAscents.AsNoTracking()
            .Where(ascent => !ascent.IsDeleted
                && ascent.ModerationStatus == FeedModerationStatus.Visible
                && ascent.Visibility != FeedVisibility.Private
                && ascent.RegisteredAtUtc != null
                && ascent.PeakName != null)
            .Where(ascent => context.Follows.Any(follow =>
                follow.FollowerId == viewerId
                && follow.FolloweeId == ascent.UserId
                && follow.Status == FollowStatus.Accepted))
            .Where(ascent => !context.Profiles.Any(profile =>
                profile.Id == ascent.UserId && profile.ModerationStatus == ProfileModerationStatus.Hidden));

    private static IQueryable<FeedAscent> After(IQueryable<FeedAscent> source, FeedCursor? cursor) =>
        cursor is null
            ? source
            : source.Where(ascent => ascent.RegisteredAtUtc < cursor.RegisteredAtUtc
                || (ascent.RegisteredAtUtc == cursor.RegisteredAtUtc && ascent.Id < cursor.AscentId));
}
