using Common.Application.Abstractions;
using Common.Contracts.Social;
using MassTransit;
using SocialService.Domain.Follows.Events;

namespace SocialService.Infrastructure.Messaging;

internal sealed class FollowAcceptedDomainEventHandler(IPublishEndpoint publishEndpoint)
    : IDomainEventHandler<FollowAcceptedDomainEvent>
{
    public Task Handle(
        FollowAcceptedDomainEvent domainEvent,
        DomainEventContext context,
        CancellationToken cancellationToken) =>
        publishEndpoint.Publish(
            new FollowAccepted
            {
                MessageId = context.MessageId,
                OccurredAtUtc = context.OccurredAtUtc,
                FollowerId = domainEvent.FollowerId,
                FolloweeId = domainEvent.FolloweeId
            },
            cancellationToken);
}
