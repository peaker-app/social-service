namespace SocialService.Domain.Notifications;

public interface INotificationRepository
{
    void Add(Notification notification);

    Task<IReadOnlyList<Notification>> ListForRecipientAsync(Guid recipientId, CancellationToken cancellationToken);

    void Remove(Notification notification);
}
