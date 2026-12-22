using Common.Application.Messaging;
using Common.Application.Pagination;
using SocialService.Application.Follows.ListFollowers;

namespace SocialService.Application.Follows.ListFollowing;

public sealed record ListFollowingQuery(Guid OwnerId, Guid? RequesterId, PageRequest Page)
    : IQuery<PagedResult<FollowListItemResponse>>;
