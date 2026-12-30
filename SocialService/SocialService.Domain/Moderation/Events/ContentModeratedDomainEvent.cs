using Common.Domain.Abstractions;

namespace SocialService.Domain.Moderation.Events;

public sealed record ContentModeratedDomainEvent(
    Guid ActionId,
    ModerationActionType Action,
    ModerationTargetType TargetType,
    Guid TargetId,
    Guid OwnerUserId) : IDomainEvent;
