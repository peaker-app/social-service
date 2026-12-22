using SocialService.Application.Blocks.BlockUser;

namespace SocialService.API.Requests;

public sealed record BlockUserRequest(Guid UserId)
{
    public BlockUserCommand ToCommand(Guid blockerId) => new(blockerId, UserId);
}
