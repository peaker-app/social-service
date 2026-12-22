using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Application.Follows.ListFollowers;

namespace SocialService.Application.Follows.ListFollowRequests;

internal sealed class ListFollowRequestsQueryHandler(IFollowReader reader)
    : IQueryHandler<ListFollowRequestsQuery, PagedResult<FollowListItemResponse>>
{
    public async Task<Result<PagedResult<FollowListItemResponse>>> Handle(
        ListFollowRequestsQuery query,
        CancellationToken cancellationToken)
    {
        Result page = query.Page.Validate();

        return page.IsFailure
            ? Result.Failure<PagedResult<FollowListItemResponse>>(page.Error)
            : await reader.ListIncomingRequestsAsync(query.UserId, query.Page, cancellationToken);
    }
}
