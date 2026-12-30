using Common.Application.Messaging;

namespace SocialService.Application.Notifications.GetUnreadNotificationCount;

public sealed record GetUnreadNotificationCountQuery(Guid RecipientId) : IQuery<UnreadNotificationCountResponse>;
