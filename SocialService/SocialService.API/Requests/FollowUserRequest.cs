using SocialService.Application.Follows.FollowUser;

namespace SocialService.API.Requests;

public sealed record FollowUserRequest(Guid UserId)
{
    public FollowUserCommand ToCommand(Guid followerId) => new(followerId, UserId);
}
