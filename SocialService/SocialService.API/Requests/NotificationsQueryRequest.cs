using SocialService.Application.Notifications.GetMyNotifications;

namespace SocialService.API.Requests;

public sealed record NotificationsQueryRequest(string? Cursor = null, int Size = GetMyNotificationsQuery.DefaultSize)
{
    public GetMyNotificationsQuery ToQuery(Guid recipientId) => new(recipientId, Cursor, Size);
}
