using Common.Application.Abstractions;
using Common.Contracts.Profiles;
using Common.Domain.Results;
using Common.Infrastructure.Persistence.Idempotency;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SocialService.Application.Profiles.ApplyProfileUpdate;
using SocialService.Domain.Profiles;
using SocialService.Infrastructure.Persistence;

namespace SocialService.Infrastructure.Messaging.Consumers;

internal sealed class ProfileUpdatedConsumer(
    ISender sender,
    SocialDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IConsumer<ProfileUpdated>
{
    public async Task Consume(ConsumeContext<ProfileUpdated> context)
    {
        ProfileUpdated message = context.Message;
        CancellationToken cancellationToken = context.CancellationToken;

        if (await IsAlreadyProcessedAsync(message.MessageId, cancellationToken))
        {
            return;
        }

        Result result = await sender.Send(ToCommand(message), cancellationToken);

        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"No se pudo proyectar el perfil del usuario {message.UserId}: {result.Error.Code}.");
        }

        dbContext.Set<ProcessedMessage>().Add(new ProcessedMessage
        {
            MessageId = message.MessageId,
            ProcessedAtUtc = dateTimeProvider.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static ApplyProfileUpdateCommand ToCommand(ProfileUpdated message) =>
        new(
            message.UserId,
            Enum.Parse<ProfileVisibility>(message.Visibility),
            DateTime.SpecifyKind(message.OccurredAtUtc, DateTimeKind.Utc));

    private Task<bool> IsAlreadyProcessedAsync(Guid messageId, CancellationToken cancellationToken) =>
        dbContext.Set<ProcessedMessage>().AnyAsync(message => message.MessageId == messageId, cancellationToken);
}
