using System.Text.Json;
using SocialService.Domain.Challenges;
using SocialService.Domain.Clubs;
using SocialService.Domain.Comments;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Follows;
using SocialService.Domain.Notifications;

namespace SocialService.Application.Notifications;

internal sealed class Notifier(INotificationRepository notificationRepository)
{
    private const string EmptyPayload = "{}";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public Task FollowedAsync(Follow follow, CancellationToken cancellationToken) =>
        NotifyAsync(
            new NotificationDraft(
                follow.FolloweeId,
                follow.IsAccepted ? NotificationType.NewFollower : NotificationType.FollowRequested,
                follow.FollowerId,
                UserSubject(follow.FollowerId),
                EmptyPayload),
            cancellationToken,
            NotificationType.NewFollower,
            NotificationType.FollowRequested);

    public Task FollowAcceptedAsync(Follow follow, CancellationToken cancellationToken) =>
        NotifyAsync(
            new NotificationDraft(follow.FollowerId, NotificationType.FollowAccepted, follow.FolloweeId, UserSubject(follow.FolloweeId), EmptyPayload),
            cancellationToken);

    public Task KudoReceivedAsync(FeedAscent ascent, Guid giverId, CancellationToken cancellationToken) =>
        NotifyAsync(
            new NotificationDraft(
                ascent.UserId,
                NotificationType.KudoReceived,
                giverId,
                new NotificationSubject(NotificationSubjectType.Ascent, ascent.Id),
                Serialize(new { peakName = ascent.PeakName })),
            cancellationToken);

    public Task CommentReceivedAsync(FeedAscent ascent, Comment comment, CancellationToken cancellationToken) =>
        NotifyAsync(
            new NotificationDraft(
                ascent.UserId,
                NotificationType.CommentReceived,
                comment.AuthorId,
                new NotificationSubject(NotificationSubjectType.Comment, comment.Id),
                Serialize(new { ascentId = ascent.Id, peakName = ascent.PeakName })),
            cancellationToken);

    public Task CompanionTaggedAsync(FeedAscent ascent, Guid companionId, CancellationToken cancellationToken) =>
        NotifyAsync(
            new NotificationDraft(
                companionId,
                NotificationType.CompanionTagged,
                ascent.UserId,
                new NotificationSubject(NotificationSubjectType.Ascent, ascent.Id),
                Serialize(new { peakName = ascent.PeakName })),
            cancellationToken);

    public void ChallengeCompleted(Challenge challenge, Guid userId) =>
        notificationRepository.Add(Notification.ChallengeCompleted(
            userId,
            challenge.Id,
            Serialize(new
            {
                kind = challenge.Kind.ToString(),
                target = challenge.Target,
                minAltitudeMeters = challenge.MinAltitude,
                year = challenge.Year,
                month = challenge.Month
            })));

    public async Task JoinRequestedAsync(Club club, Guid requesterId, CancellationToken cancellationToken)
    {
        foreach (Guid managerId in club.ManagerIds)
        {
            await NotifyAsync(
                new NotificationDraft(managerId, NotificationType.ClubJoinRequested, requesterId, ClubSubject(club), ClubPayload(club)),
                cancellationToken);
        }
    }

    public Task InvitedAsync(Club club, Guid inviterId, Guid inviteeId, CancellationToken cancellationToken) =>
        NotifyAsync(
            new NotificationDraft(inviteeId, NotificationType.ClubInvitation, inviterId, ClubSubject(club), ClubPayload(club)),
            cancellationToken);

    private async Task NotifyAsync(
        NotificationDraft draft,
        CancellationToken cancellationToken,
        params NotificationType[] replaces)
    {
        if (draft.RecipientId == draft.ActorId)
        {
            return;
        }

        foreach (NotificationType type in replaces.Length == 0 ? [draft.Type] : replaces)
        {
            await ForgetAsync(draft with { Type = type }, cancellationToken);
        }

        notificationRepository.Add(Notification.FromActor(draft));
    }

    private async Task ForgetAsync(NotificationDraft draft, CancellationToken cancellationToken)
    {
        foreach (Notification previous in await notificationRepository.ListSameAsync(draft, cancellationToken))
        {
            notificationRepository.Remove(previous);
        }
    }

    private static NotificationSubject UserSubject(Guid userId) => new(NotificationSubjectType.User, userId);

    private static NotificationSubject ClubSubject(Club club) => new(NotificationSubjectType.Club, club.Id);

    private static string ClubPayload(Club club) => Serialize(new { clubName = club.Name, clubSlug = club.Slug });

    private static string Serialize(object payload) => JsonSerializer.Serialize(payload, SerializerOptions);
}
