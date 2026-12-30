using Common.Application.Messaging;

namespace SocialService.Application.Blocks.UnblockUser;

public sealed record UnblockUserCommand(Guid BlockerId, Guid BlockedId) : ICommand;
