using Common.Application.Messaging;
using Common.Application.Pagination;
using SocialService.Application.Follows.ListFollowers;

namespace SocialService.Application.Follows.ListFollowers;

public sealed record ListFollowersQuery(Guid OwnerId, Guid? RequesterId, PageRequest Page)
    : IQuery<PagedResult<FollowListItemResponse>>;
