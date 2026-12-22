using Common.Application.Messaging;
using Common.Application.Pagination;
using SocialService.Application.Follows.ListFollowers;

namespace SocialService.Application.Follows.ListSentFollowRequests;

public sealed record ListSentFollowRequestsQuery(Guid UserId, PageRequest Page) : IQuery<PagedResult<FollowListItemResponse>>;
