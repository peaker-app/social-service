using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Contracts.Profiles;
using MediatR;
using SocialService.Application.Profiles.ApplyProfileUpdate;
using SocialService.Domain.Profiles;
using SocialService.Infrastructure.Persistence;

namespace SocialService.Infrastructure.Messaging.Consumers;

internal sealed class ProfileUpdatedConsumer(
    ISender sender,
    SocialDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IdempotentConsumer<ProfileUpdated>(sender, dbContext, dateTimeProvider)
{
    protected override ICommand ToCommand(ProfileUpdated message) =>
        new ApplyProfileUpdateCommand(
            message.UserId,
            new ProfileSnapshot(Enum.Parse<ProfileVisibility>(message.Visibility), message.CountryCode, Utc(message.OccurredAtUtc), message.DisplayName));

    protected override string Describe(ProfileUpdated message) =>
        $"No se pudo proyectar el perfil del usuario {message.UserId}";
}
