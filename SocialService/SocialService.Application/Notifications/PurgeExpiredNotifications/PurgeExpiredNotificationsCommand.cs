using Common.Application.Messaging;
using SocialService.Domain.Notifications;

namespace SocialService.Application.Notifications.PurgeExpiredNotifications;

public sealed record PurgeExpiredNotificationsCommand(NotificationPurge Purge) : ICommand<int>;
