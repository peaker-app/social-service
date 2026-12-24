using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Notifications;

namespace SocialService.Application.Notifications.PurgeExpiredNotifications;

internal sealed class PurgeExpiredNotificationsCommandHandler(INotificationRepository notificationRepository)
    : ICommandHandler<PurgeExpiredNotificationsCommand, int>
{
    public async Task<Result<int>> Handle(PurgeExpiredNotificationsCommand command, CancellationToken cancellationToken) =>
        await notificationRepository.PurgeAsync(command.Purge, cancellationToken);
}
