using Common.Application.Messaging;
using SocialService.Application.Feed.GetFeed;

namespace SocialService.Application.Notifications.GetMyNotifications;

public sealed record GetMyNotificationsQuery(Guid RecipientId, string? Cursor, int Size)
    : IQuery<CursorPage<NotificationResponse>>
{
    public const int DefaultSize = 20;

    public const int MaxSize = 50;
}
