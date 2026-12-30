namespace SocialService.Domain.Notifications;

public interface INotificationRepository
{
    void Add(Notification notification);

    Task<Notification?> GetAsync(Guid notificationId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Notification>> ListForRecipientAsync(Guid recipientId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Notification>> ListCausedByAsync(Guid actorId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Notification>> ListSameAsync(NotificationDraft draft, CancellationToken cancellationToken);

    Task<IReadOnlyList<Notification>> ListUnreadUpToAsync(Guid recipientId, Guid upTo, CancellationToken cancellationToken);

    Task<int> PurgeAsync(NotificationPurge purge, CancellationToken cancellationToken);

    void Remove(Notification notification);
}
