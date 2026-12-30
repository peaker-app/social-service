using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Application.Follows.ListFollowers;

namespace SocialService.Application.Follows.ListSentFollowRequests;

internal sealed class ListSentFollowRequestsQueryHandler(IFollowReader reader)
    : IQueryHandler<ListSentFollowRequestsQuery, PagedResult<FollowListItemResponse>>
{
    public async Task<Result<PagedResult<FollowListItemResponse>>> Handle(
        ListSentFollowRequestsQuery query,
        CancellationToken cancellationToken)
    {
        Result page = query.Page.Validate();

        return page.IsFailure
            ? Result.Failure<PagedResult<FollowListItemResponse>>(page.Error)
            : await reader.ListSentRequestsAsync(query.UserId, query.Page, cancellationToken);
    }
}
