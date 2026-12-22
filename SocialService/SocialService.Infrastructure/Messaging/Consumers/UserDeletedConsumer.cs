using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Contracts.Users;
using MediatR;
using SocialService.Application.Users.DeleteUserSocialData;
using SocialService.Infrastructure.Persistence;

namespace SocialService.Infrastructure.Messaging.Consumers;

internal sealed class UserDeletedConsumer(
    ISender sender,
    SocialDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IdempotentConsumer<UserDeleted>(sender, dbContext, dateTimeProvider)
{
    protected override ICommand ToCommand(UserDeleted message) => new DeleteUserSocialDataCommand(message.UserId);

    protected override string Describe(UserDeleted message) =>
        $"No se pudieron borrar los datos sociales del usuario {message.UserId}";
}
