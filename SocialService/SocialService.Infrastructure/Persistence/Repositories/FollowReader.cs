using Common.Application.Pagination;
using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Application.Follows.ListFollowers;
using SocialService.Domain.Follows;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class FollowReader(SocialDbContext context) : IFollowReader
{
    public Task<PagedResult<FollowListItemResponse>> ListFollowersAsync(
        FollowListRequest request,
        CancellationToken cancellationToken) =>
        PaginateAsync(
            Accepted()
                .Where(follow => follow.FolloweeId == request.OwnerId)
                .Where(follow => !BlockedUsersOf(request.RequesterId).Contains(follow.FollowerId))
                .OrderByDescending(follow => follow.AcceptedAtUtc)
                .ThenByDescending(follow => follow.Id)
                .Select(follow => new FollowListItemResponse(follow.FollowerId, follow.AcceptedAtUtc!.Value)),
            request.Page,
            cancellationToken);

    public Task<PagedResult<FollowListItemResponse>> ListFollowingAsync(
        FollowListRequest request,
        CancellationToken cancellationToken) =>
        PaginateAsync(
            Accepted()
                .Where(follow => follow.FollowerId == request.OwnerId)
                .Where(follow => !BlockedUsersOf(request.RequesterId).Contains(follow.FolloweeId))
                .OrderByDescending(follow => follow.AcceptedAtUtc)
                .ThenByDescending(follow => follow.Id)
                .Select(follow => new FollowListItemResponse(follow.FolloweeId, follow.AcceptedAtUtc!.Value)),
            request.Page,
            cancellationToken);

    public Task<PagedResult<FollowListItemResponse>> ListIncomingRequestsAsync(
        Guid userId,
        PageRequest page,
        CancellationToken cancellationToken) =>
        PaginateAsync(
            Pending()
                .Where(follow => follow.FolloweeId == userId)
                .OrderByDescending(follow => follow.RequestedAtUtc)
                .ThenByDescending(follow => follow.Id)
                .Select(follow => new FollowListItemResponse(follow.FollowerId, follow.RequestedAtUtc)),
            page,
            cancellationToken);

    public Task<PagedResult<FollowListItemResponse>> ListSentRequestsAsync(
        Guid userId,
        PageRequest page,
        CancellationToken cancellationToken) =>
        PaginateAsync(
            Pending()
                .Where(follow => follow.FollowerId == userId)
                .OrderByDescending(follow => follow.RequestedAtUtc)
                .ThenByDescending(follow => follow.Id)
                .Select(follow => new FollowListItemResponse(follow.FolloweeId, follow.RequestedAtUtc)),
            page,
            cancellationToken);

    public async Task<FollowCounts> CountAsync(Guid userId, CancellationToken cancellationToken)
    {
        int followers = await Accepted().CountAsync(follow => follow.FolloweeId == userId, cancellationToken);
        int following = await Accepted().CountAsync(follow => follow.FollowerId == userId, cancellationToken);

        return new FollowCounts(followers, following);
    }

    public async Task<FollowExport> ExportAsync(Guid userId, CancellationToken cancellationToken)
    {
        PageRequest everything = new(PageRequest.MinPage, int.MaxValue);
        FollowListRequest mine = new(userId, null, everything);

        return new FollowExport(
            (await ListFollowingAsync(mine, cancellationToken)).Items,
            (await ListFollowersAsync(mine, cancellationToken)).Items,
            (await ListSentRequestsAsync(userId, everything, cancellationToken)).Items,
            (await ListIncomingRequestsAsync(userId, everything, cancellationToken)).Items);
    }

    private IQueryable<Follow> Accepted() =>
        context.Follows.AsNoTracking().Where(follow => follow.Status == FollowStatus.Accepted);

    private IQueryable<Guid> BlockedUsersOf(Guid? requesterId) =>
        context.Blocks.AsNoTracking()
            .Where(block => requesterId != null && (block.BlockerId == requesterId || block.BlockedId == requesterId))
            .Select(block => block.BlockerId == requesterId ? block.BlockedId : block.BlockerId);

    private IQueryable<Follow> Pending() =>
        context.Follows.AsNoTracking().Where(follow => follow.Status == FollowStatus.Pending);

    private static async Task<PagedResult<FollowListItemResponse>> PaginateAsync(
        IQueryable<FollowListItemResponse> ordered,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        int totalCount = await ordered.CountAsync(cancellationToken);
        List<FollowListItemResponse> items = await ordered.Skip(page.Skip).Take(page.Size).ToListAsync(cancellationToken);

        return new PagedResult<FollowListItemResponse>(items, page.Page, page.Size, totalCount);
    }
}
