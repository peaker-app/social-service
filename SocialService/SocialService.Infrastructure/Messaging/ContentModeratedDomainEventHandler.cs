using Common.Application.Abstractions;
using Common.Contracts.Moderation;
using MassTransit;
using SocialService.Domain.Moderation;
using SocialService.Domain.Moderation.Events;

namespace SocialService.Infrastructure.Messaging;

internal sealed class ContentModeratedDomainEventHandler(IPublishEndpoint publishEndpoint)
    : IDomainEventHandler<ContentModeratedDomainEvent>
{
    public Task Handle(
        ContentModeratedDomainEvent domainEvent,
        DomainEventContext context,
        CancellationToken cancellationToken) =>
        domainEvent.Action is ModerationActionType.Hide
            ? publishEndpoint.Publish(
                new ContentHidden
                {
                    MessageId = context.MessageId,
                    OccurredAtUtc = context.OccurredAtUtc,
                    TargetType = domainEvent.TargetType.ToString(),
                    TargetId = domainEvent.TargetId,
                    OwnerUserId = domainEvent.OwnerUserId,
                    ActionId = domainEvent.ActionId
                },
                cancellationToken)
            : publishEndpoint.Publish(
                new ContentRestored
                {
                    MessageId = context.MessageId,
                    OccurredAtUtc = context.OccurredAtUtc,
                    TargetType = domainEvent.TargetType.ToString(),
                    TargetId = domainEvent.TargetId,
                    OwnerUserId = domainEvent.OwnerUserId,
                    ActionId = domainEvent.ActionId
                },
                cancellationToken);
}
