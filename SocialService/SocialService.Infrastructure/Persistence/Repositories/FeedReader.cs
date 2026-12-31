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
        IQueryable<FeedAscent> page = source
            .OrderByDescending(ascent => ascent.RegisteredAtUtc)
            .ThenByDescending(ascent => ascent.Id)
            .Take(take);

        List<FeedItemResponse> items = await ToItems(page, viewerId).ToListAsync(cancellationToken);

        return items.Count == 0 ? items : await WithVisibleCompanionsAsync(items, cancellationToken);
    }

    private IQueryable<FeedItemResponse> ToItems(IQueryable<FeedAscent> page, Guid? viewerId)
    {
        Expression<Func<Comment, bool>> shown = CommentVisibility.ShownTo(context, viewerId);

        return page.Select(ascent => new FeedItemResponse(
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
            context.Kudos.Any(kudo => kudo.AscentId == ascent.Id && kudo.UserId == viewerId),
            Array.Empty<Guid>()));
    }

    private async Task<IReadOnlyList<FeedItemResponse>> WithVisibleCompanionsAsync(
        List<FeedItemResponse> items,
        CancellationToken cancellationToken)
    {
        List<Guid> ascentIds = [.. items.Select(item => item.AscentId)];

        ILookup<Guid, Guid> companions = (await TaggedPairs(
                    context.Set<FeedAscentCompanion>().Where(companion => ascentIds.Contains(companion.AscentId)),
                    context.FeedAscents)
                .Where(TagStillShown())
                .Select(pair => new { AscentId = pair.Ascent.Id, pair.CompanionId })
                .ToListAsync(cancellationToken))
            .ToLookup(pair => pair.AscentId, pair => pair.CompanionId);

        return [.. items.Select(item => item with { CompanionIds = [.. companions[item.AscentId]] })];
    }

    private IQueryable<FeedAscent> Listable() =>
        context.FeedAscents.AsNoTracking()
            .Where(ascent => !ascent.IsDeleted
                && ascent.ModerationStatus == FeedModerationStatus.Visible
                && ascent.RegisteredAtUtc != null
                && ascent.PeakName != null);

    private IQueryable<FeedAscent> ListableFor(Guid viewerId) =>
        ListableFromShownAuthors().Where(FollowsAuthor(viewerId))
            .Concat(TaggedListableFor(viewerId))
            .Concat(Listable().Where(ascent => ascent.UserId == viewerId));

    private IQueryable<FeedAscent> ListableFromShownAuthors() =>
        Listable()
            .Where(ascent => ascent.Visibility != FeedVisibility.Private)
            .Where(ascent => !context.Profiles.Any(profile =>
                profile.Id == ascent.UserId && profile.ModerationStatus == ProfileModerationStatus.Hidden));

    private Expression<Func<FeedAscent, bool>> FollowsAuthor(Guid viewerId) =>
        ascent => context.Follows.Any(follow =>
            follow.FollowerId == viewerId
            && follow.FolloweeId == ascent.UserId
            && follow.Status == FollowStatus.Accepted);

    private IQueryable<FeedAscent> TaggedListableFor(Guid viewerId)
    {
        IQueryable<Guid> followed = FollowedBy(viewerId);
        IQueryable<FeedAscentCompanion> nearby = context.Set<FeedAscentCompanion>()
            .Where(companion => companion.UserId == viewerId || followed.Contains(companion.UserId));

        return TaggedPairs(nearby, ListableFromShownAuthors())
            .Where(pair => pair.Ascent.UserId != viewerId && !followed.Contains(pair.Ascent.UserId))
            .Where(ExpressionUnion.AnyOf(TagsTheViewer(viewerId), TagsInPublicOfAPublicProfile()))
            .Where(TagStillShown())
            .Where(pair => !context.Blocks.Any(block => block.BlockerId == pair.Ascent.UserId && block.BlockedId == viewerId))
            .Where(pair => !context.Blocks.Any(block => block.BlockerId == viewerId && block.BlockedId == pair.Ascent.UserId))
            .Select(pair => pair.Ascent)
            .Distinct();
    }

    private static IQueryable<TaggedPair> TaggedPairs(IQueryable<FeedAscentCompanion> companions, IQueryable<FeedAscent> ascents) =>
        companions.SelectMany(companion => ascents
            .Where(ascent => ascent.Id == companion.AscentId)
            .OrderBy(ascent => ascent.Id)
            .Take(1)
            .Select(ascent => new TaggedPair { Ascent = ascent, CompanionId = companion.UserId }));

    private static Expression<Func<TaggedPair, bool>> TagsTheViewer(Guid viewerId) =>
        pair => pair.CompanionId == viewerId;

    private IQueryable<Guid> FollowedBy(Guid viewerId) =>
        context.Follows
            .Where(follow => follow.FollowerId == viewerId && follow.Status == FollowStatus.Accepted)
            .Select(follow => follow.FolloweeId);

    private Expression<Func<TaggedPair, bool>> TagsInPublicOfAPublicProfile() =>
        pair => pair.Ascent.Visibility == FeedVisibility.Public
            && context.Profiles.Any(profile => profile.Id == pair.Ascent.UserId && profile.Visibility == ProfileVisibility.Public);

    private Expression<Func<TaggedPair, bool>> TagStillShown() =>
        pair => !context.Blocks.Any(block => block.BlockerId == pair.Ascent.UserId && block.BlockedId == pair.CompanionId)
            && !context.Blocks.Any(block => block.BlockerId == pair.CompanionId && block.BlockedId == pair.Ascent.UserId)
            && !context.Profiles.Any(profile =>
                profile.Id == pair.CompanionId && profile.ModerationStatus == ProfileModerationStatus.Hidden);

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

    private sealed class TaggedPair
    {
        public required FeedAscent Ascent { get; init; }

        public Guid CompanionId { get; init; }
    }
}
