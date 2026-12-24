using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Application.Feed.GetFeed;
using SocialService.Domain.Clubs;
using SocialService.Domain.Comments;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed partial class FeedReader(SocialDbContext context) : IFeedReader
{
    public Task<IReadOnlyList<FeedItemResponse>> ListAsync(FeedPageRequest request, CancellationToken cancellationToken) =>
        PageAsync(After(ListableFor(request.ViewerId), request.After), request.ViewerId, request.Take, cancellationToken);

    public Task<IReadOnlyList<FeedItemResponse>> ListClubActivityAsync(ClubActivityRequest request, CancellationToken cancellationToken) =>
        PageAsync(After(ClubActivityFor(request), request.After), request.ViewerId, request.Take, cancellationToken);

    private async Task<IReadOnlyList<FeedItemResponse>> PageAsync(
        IQueryable<FeedAscent> source,
        Guid? viewerId,
        int take,
        CancellationToken cancellationToken)
    {
        Expression<Func<Comment, bool>> shown = CommentVisibility.ShownTo(context, viewerId);

        return await source
            .OrderByDescending(ascent => ascent.RegisteredAtUtc)
            .ThenByDescending(ascent => ascent.Id)
            .Take(take)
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
                context.Kudos.Any(kudo => kudo.AscentId == ascent.Id && kudo.UserId == viewerId)))
            .ToListAsync(cancellationToken);
    }

    private IQueryable<FeedAscent> Listable() =>
        context.FeedAscents.AsNoTracking()
            .Where(ascent => !ascent.IsDeleted
                && ascent.ModerationStatus == FeedModerationStatus.Visible
                && ascent.RegisteredAtUtc != null
                && ascent.PeakName != null);

    private IQueryable<FeedAscent> ListableFor(Guid viewerId) =>
        Listable()
            .Where(ascent => ascent.Visibility != FeedVisibility.Private)
            .Where(ascent => context.Follows.Any(follow =>
                follow.FollowerId == viewerId
                && follow.FolloweeId == ascent.UserId
                && follow.Status == FollowStatus.Accepted))
            .Where(ascent => !context.Profiles.Any(profile =>
                profile.Id == ascent.UserId && profile.ModerationStatus == ProfileModerationStatus.Hidden));

    private IQueryable<FeedAscent> ClubActivityFor(ClubActivityRequest request) =>
        Listable()
            .Where(ascent => context.Set<ClubMembership>().Any(membership =>
                membership.ClubId == request.ClubId
                && membership.UserId == ascent.UserId
                && membership.Status == ClubMembershipStatus.Active))
            .Where(FeedAscentVisibility.VisibleTo(context, request.ViewerId));

    private static IQueryable<FeedAscent> After(IQueryable<FeedAscent> source, FeedCursor? cursor) =>
        cursor is null
            ? source
            : source.Where(ascent => ascent.RegisteredAtUtc < cursor.RegisteredAtUtc
                || (ascent.RegisteredAtUtc == cursor.RegisteredAtUtc && ascent.Id < cursor.AscentId));
}
