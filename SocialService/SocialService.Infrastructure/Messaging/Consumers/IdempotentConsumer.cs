using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Contracts.Abstractions;
using Common.Domain.Results;
using Common.Infrastructure.Persistence.Idempotency;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SocialService.Infrastructure.Persistence;

namespace SocialService.Infrastructure.Messaging.Consumers;

internal abstract class IdempotentConsumer<TMessage>(
    ISender sender,
    SocialDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IConsumer<TMessage>
    where TMessage : IntegrationEvent
{
    public async Task Consume(ConsumeContext<TMessage> context)
    {
        TMessage message = context.Message;
        CancellationToken cancellationToken = context.CancellationToken;

        if (await dbContext.Set<ProcessedMessage>().AnyAsync(processed => processed.MessageId == message.MessageId, cancellationToken))
        {
            return;
        }

        Result result = await sender.Send(ToCommand(message), cancellationToken);

        if (result.IsFailure)
        {
            throw new InvalidOperationException($"{Describe(message)}: {result.Error.Code}.");
        }

        dbContext.Set<ProcessedMessage>().Add(new ProcessedMessage
        {
            MessageId = message.MessageId,
            ProcessedAtUtc = dateTimeProvider.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    protected static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    protected abstract ICommand ToCommand(TMessage message);

    protected abstract string Describe(TMessage message);
}
