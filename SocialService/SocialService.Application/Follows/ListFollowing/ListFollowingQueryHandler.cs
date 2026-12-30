using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Application.Follows.ListFollowers;

namespace SocialService.Application.Follows.ListFollowing;

internal sealed class ListFollowingQueryHandler(FollowListAccess access, IFollowReader reader)
    : IQueryHandler<ListFollowingQuery, PagedResult<FollowListItemResponse>>
{
    public async Task<Result<PagedResult<FollowListItemResponse>>> Handle(
        ListFollowingQuery query,
        CancellationToken cancellationToken)
    {
        Result page = query.Page.Validate();

        if (page.IsFailure)
        {
            return Result.Failure<PagedResult<FollowListItemResponse>>(page.Error);
        }

        Result allowed = await access.EnsureCanListAsync(query.OwnerId, query.RequesterId, cancellationToken);

        return allowed.IsFailure
            ? Result.Failure<PagedResult<FollowListItemResponse>>(allowed.Error)
            : await reader.ListFollowingAsync(
                new FollowListRequest(query.OwnerId, query.RequesterId, query.Page), cancellationToken);
    }
}
