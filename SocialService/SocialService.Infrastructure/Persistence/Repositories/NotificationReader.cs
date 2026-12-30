using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Application.Notifications.GetMyNotifications;
using SocialService.Domain.Notifications;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class NotificationReader(SocialDbContext context) : INotificationReader
{
    public async Task<IReadOnlyList<NotificationResponse>> ListAsync(
        NotificationPageRequest request,
        CancellationToken cancellationToken)
    {
        List<Notification> rows = await OfRecipient(request.RecipientId)
            .Where(new NotificationVisibility(context).Shown())
            .Where(notification => request.Before == null || notification.Id < request.Before)
            .OrderByDescending(notification => notification.Id)
            .Take(request.Take)
            .ToListAsync(cancellationToken);

        return [.. rows.Select(ToResponse)];
    }

    public async Task<IReadOnlyList<NotificationResponse>> ListAllAsync(Guid recipientId, CancellationToken cancellationToken)
    {
        List<Notification> rows = await OfRecipient(recipientId)
            .OrderByDescending(notification => notification.Id)
            .ToListAsync(cancellationToken);

        return [.. rows.Select(ToResponse)];
    }

    public Task<int> CountUnreadAsync(Guid recipientId, CancellationToken cancellationToken) =>
        OfRecipient(recipientId)
            .Where(notification => notification.ReadAtUtc == null)
            .Where(new NotificationVisibility(context).Shown())
            .CountAsync(cancellationToken);

    private IQueryable<Notification> OfRecipient(Guid recipientId) =>
        context.Notifications.AsNoTracking().Where(notification => notification.RecipientId == recipientId);

    private static NotificationResponse ToResponse(Notification notification)
    {
        using JsonDocument payload = JsonDocument.Parse(notification.Payload);

        return new NotificationResponse(
            notification.Id,
            notification.Type.ToString(),
            notification.ActorId,
            notification.SubjectType.ToString(),
            notification.SubjectId,
            payload.RootElement.Clone(),
            notification.CreatedAtUtc,
            notification.ReadAtUtc);
    }
}
