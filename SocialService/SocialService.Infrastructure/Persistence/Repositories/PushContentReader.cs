using Microsoft.EntityFrameworkCore;
using SocialService.Application.Abstractions;
using SocialService.Application.Notifications.Push;
using SocialService.Domain.Notifications;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class PushContentReader(SocialDbContext context) : IPushContentReader
{
    private const string InboxPath = "/dashboard/notifications";

    public async Task<PushContent?> ReadAsync(Guid notificationId, CancellationToken cancellationToken)
    {
        Notification? notification = await context.Notifications.AsNoTracking()
            .Where(candidate => candidate.Id == notificationId)
            .Where(new NotificationVisibility(context).Shown())
            .FirstOrDefaultAsync(cancellationToken);

        if (notification is null)
        {
            return null;
        }

        (string? subjectName, Guid? ascentId) = await SubjectOfAsync(notification, cancellationToken);
        string path = ascentId is Guid id ? $"/ascents/{id}" : InboxPath;

        return new PushContent(notification.Id, notification.RecipientId, notification.Type, await ActorNameAsync(notification, cancellationToken), subjectName, path);
    }

    private async Task<string?> ActorNameAsync(Notification notification, CancellationToken cancellationToken) =>
        notification.ActorId is not Guid actorId
            ? null
            : await context.Profiles.AsNoTracking()
                .Where(profile => profile.Id == actorId)
                .Select(profile => profile.DisplayName)
                .FirstOrDefaultAsync(cancellationToken);

    private async Task<(string? Name, Guid? AscentId)> SubjectOfAsync(Notification notification, CancellationToken cancellationToken) =>
        notification.SubjectType switch
        {
            NotificationSubjectType.Ascent => (await PeakNameAsync(notification.SubjectId, cancellationToken), notification.SubjectId),
            NotificationSubjectType.Comment => await CommentedAscentAsync(notification.SubjectId, cancellationToken),
            NotificationSubjectType.Club => (await ClubNameAsync(notification.SubjectId, cancellationToken), null),
            _ => (null, null)
        };

    private async Task<(string? Name, Guid? AscentId)> CommentedAscentAsync(Guid commentId, CancellationToken cancellationToken)
    {
        Guid? ascentId = await context.Comments.AsNoTracking()
            .Where(comment => comment.Id == commentId)
            .Select(comment => (Guid?)comment.AscentId)
            .FirstOrDefaultAsync(cancellationToken);

        return ascentId is Guid id ? (await PeakNameAsync(id, cancellationToken), id) : (null, null);
    }

    private Task<string?> PeakNameAsync(Guid ascentId, CancellationToken cancellationToken) =>
        context.FeedAscents.AsNoTracking()
            .Where(ascent => ascent.Id == ascentId)
            .Select(ascent => ascent.PeakName)
            .FirstOrDefaultAsync(cancellationToken);

    private Task<string?> ClubNameAsync(Guid clubId, CancellationToken cancellationToken) =>
        context.Clubs.AsNoTracking()
            .Where(club => club.Id == clubId)
            .Select(club => (string?)club.Name)
            .FirstOrDefaultAsync(cancellationToken);
}
