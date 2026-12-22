namespace SocialService.Application.Follows.ListFollowers;

public sealed record FollowListItemResponse(Guid UserId, DateTime SinceUtc);
