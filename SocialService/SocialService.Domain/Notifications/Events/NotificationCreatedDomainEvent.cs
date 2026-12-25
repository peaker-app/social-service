using Common.Domain.Abstractions;

namespace SocialService.Domain.Notifications.Events;

public sealed record NotificationCreatedDomainEvent(Guid NotificationId) : IDomainEvent;
