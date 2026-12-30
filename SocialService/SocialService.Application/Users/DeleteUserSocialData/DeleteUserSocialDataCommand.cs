using Common.Application.Messaging;

namespace SocialService.Application.Users.DeleteUserSocialData;

public sealed record DeleteUserSocialDataCommand(Guid UserId) : ICommand;
