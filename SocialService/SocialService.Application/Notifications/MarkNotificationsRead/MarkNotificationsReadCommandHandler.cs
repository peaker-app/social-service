using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Notifications;

namespace SocialService.Application.Notifications.MarkNotificationsRead;

internal sealed class MarkNotificationsReadCommandHandler(
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<MarkNotificationsReadCommand>
{
    public async Task<Result> Handle(MarkNotificationsReadCommand command, CancellationToken cancellationToken)
    {
        DateTime now = dateTimeProvider.UtcNow;

        foreach (Notification notification in await notificationRepository.ListUnreadUpToAsync(
            command.RecipientId, command.UpTo, cancellationToken))
        {
            notification.MarkRead(now);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
