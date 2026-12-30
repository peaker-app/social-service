using SocialService.Application.Notifications.GetMyNotifications;

namespace SocialService.Application.Abstractions;

public interface INotificationReader
{
    Task<IReadOnlyList<NotificationResponse>> ListAsync(NotificationPageRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<NotificationResponse>> ListAllAsync(Guid recipientId, CancellationToken cancellationToken);

    Task<int> CountUnreadAsync(Guid recipientId, CancellationToken cancellationToken);
}
