using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Notifications;

namespace SocialService.Application.Notifications.MarkNotificationRead;

internal sealed class MarkNotificationReadCommandHandler(
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<MarkNotificationReadCommand>
{
    public async Task<Result> Handle(MarkNotificationReadCommand command, CancellationToken cancellationToken)
    {
        Notification? notification = await notificationRepository.GetAsync(command.NotificationId, cancellationToken);

        if (notification is null || notification.RecipientId != command.RecipientId)
        {
            return Result.Failure(NotificationErrors.NotFound);
        }

        notification.MarkRead(dateTimeProvider.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
