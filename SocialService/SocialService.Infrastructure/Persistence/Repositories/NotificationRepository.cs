using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Notifications;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class NotificationRepository(SocialDbContext context) : INotificationRepository
{
    public void Add(Notification notification) => context.Notifications.Add(notification);

    public Task<Notification?> GetAsync(Guid notificationId, CancellationToken cancellationToken) =>
        context.Notifications.FirstOrDefaultAsync(notification => notification.Id == notificationId, cancellationToken);

    public async Task<IReadOnlyList<Notification>> ListForRecipientAsync(Guid recipientId, CancellationToken cancellationToken) =>
        await context.Notifications.Where(notification => notification.RecipientId == recipientId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Notification>> ListCausedByAsync(Guid actorId, CancellationToken cancellationToken) =>
        await context.Notifications.Where(notification => notification.ActorId == actorId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Notification>> ListSameAsync(NotificationDraft draft, CancellationToken cancellationToken) =>
        await context.Notifications
            .Where(notification => notification.RecipientId == draft.RecipientId
                && notification.Type == draft.Type
                && notification.ActorId == draft.ActorId
                && notification.SubjectId == draft.Subject.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Notification>> ListUnreadUpToAsync(Guid recipientId, Guid upTo, CancellationToken cancellationToken) =>
        await context.Notifications
            .Where(notification => notification.RecipientId == recipientId
                && notification.ReadAtUtc == null
                && notification.Id <= upTo)
            .ToListAsync(cancellationToken);

    public Task<int> PurgeAsync(NotificationPurge purge, CancellationToken cancellationToken) =>
        context.Notifications
            .Where(notification => notification.Type == NotificationType.ModerationDecision
                ? notification.CreatedAtUtc < purge.ModerationBeforeUtc
                : (notification.ReadAtUtc != null && notification.ReadAtUtc < purge.ReadBeforeUtc)
                    || (notification.ReadAtUtc == null && notification.CreatedAtUtc < purge.UnreadBeforeUtc))
            .ExecuteDeleteAsync(cancellationToken);

    public void Remove(Notification notification) => context.Notifications.Remove(notification);
}
