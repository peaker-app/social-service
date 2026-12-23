using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Notifications;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class NotificationRepository(SocialDbContext context) : INotificationRepository
{
    public void Add(Notification notification) => context.Notifications.Add(notification);

    public async Task<IReadOnlyList<Notification>> ListForRecipientAsync(Guid recipientId, CancellationToken cancellationToken) =>
        await context.Notifications.Where(notification => notification.RecipientId == recipientId).ToListAsync(cancellationToken);

    public void Remove(Notification notification) => context.Notifications.Remove(notification);
}
