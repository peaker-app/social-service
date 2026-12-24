using Common.Application.Pagination;
using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Application.Peaks;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Follows;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed partial class FeedReader
{
    public async Task<PagedResult<FollowedClimberResponse>> ListFollowedClimbersAsync(
        FollowedClimberListRequest request,
        CancellationToken cancellationToken)
    {
        IQueryable<FollowedClimberRow> climbers = FollowedClimbersOf(request);
        int totalCount = await climbers.CountAsync(cancellationToken);

        List<FollowedClimberResponse> items = await climbers
            .OrderByDescending(climber => climber.Last)
            .ThenByDescending(climber => climber.Ascents)
            .ThenBy(climber => climber.UserId)
            .Skip(request.Page.Skip)
            .Take(request.Page.Size)
            .Select(climber => new FollowedClimberResponse(climber.UserId, climber.Ascents, climber.Last))
            .ToListAsync(cancellationToken);

        return new PagedResult<FollowedClimberResponse>(items, request.Page.Page, request.Page.Size, totalCount);
    }

    private IQueryable<FollowedClimberRow> FollowedClimbersOf(FollowedClimberListRequest request) =>
        Listable()
            .Where(ascent => ascent.PeakId == request.PeakId && ascent.Visibility != FeedVisibility.Private)
            .Where(ascent => context.Follows.Any(follow =>
                follow.FollowerId == request.RequesterId
                && follow.FolloweeId == ascent.UserId
                && follow.Status == FollowStatus.Accepted))
            .Where(FeedAscentVisibility.VisibleTo(context, request.RequesterId))
            .GroupBy(ascent => ascent.UserId)
            .Select(group => new FollowedClimberRow
            {
                UserId = group.Key,
                Ascents = group.Count(),
                Last = group.Max(ascent => ascent.AscentDate)
            });

    private sealed class FollowedClimberRow
    {
        public Guid UserId { get; init; }

        public int Ascents { get; init; }

        public DateOnly Last { get; init; }
    }
}
