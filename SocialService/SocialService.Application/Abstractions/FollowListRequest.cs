using Common.Application.Pagination;

namespace SocialService.Application.Abstractions;

public sealed record FollowListRequest(Guid OwnerId, Guid? RequesterId, PageRequest Page);
