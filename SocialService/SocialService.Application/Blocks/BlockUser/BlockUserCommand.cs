using Common.Application.Messaging;

namespace SocialService.Application.Blocks.BlockUser;

public sealed record BlockUserCommand(Guid BlockerId, Guid BlockedId) : ICommand<BlockResponse>;
