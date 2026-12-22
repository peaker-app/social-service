using SocialService.Application.Follows.ListFollowers;

namespace SocialService.Application.Abstractions;

public sealed record FollowExport(
    IReadOnlyList<FollowListItemResponse> Following,
    IReadOnlyList<FollowListItemResponse> Followers,
    IReadOnlyList<FollowListItemResponse> SentRequests,
    IReadOnlyList<FollowListItemResponse> ReceivedRequests);
