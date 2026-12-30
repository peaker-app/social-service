using SocialService.Application.Notifications.Push;

namespace SocialService.Application.Abstractions;

public interface IPushContentReader
{
    Task<PushContent?> ReadAsync(Guid notificationId, CancellationToken cancellationToken);
}
