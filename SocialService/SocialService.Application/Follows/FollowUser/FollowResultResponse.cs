namespace SocialService.Application.Follows.FollowUser;

public sealed record FollowResultResponse(Guid UserId, string Status)
{
    public const string Following = nameof(Following);
    public const string Requested = nameof(Requested);
}
