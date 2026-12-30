using Common.Domain.Abstractions;
using SocialService.Domain.Notifications.Events;

namespace SocialService.Domain.Notifications;

public sealed class Notification : AggregateRoot
{
    private Notification()
    {
    }

    private Notification(Guid id, Guid recipientId, NotificationType type) : base(id)
    {
        RecipientId = recipientId;
        Type = type;
    }

    public Guid RecipientId { get; private set; }

    public NotificationType Type { get; private set; }

    public Guid? ActorId { get; private set; }

    public NotificationSubjectType SubjectType { get; private set; }

    public Guid SubjectId { get; private set; }

    public string Payload { get; private set; } = "{}";

    public DateTime? ReadAtUtc { get; private set; }

    public static Notification ModerationDecision(Guid recipientId, Guid actionId, string payload) =>
        Created(new Notification(Guid.CreateVersion7(), recipientId, NotificationType.ModerationDecision)
        {
            SubjectType = NotificationSubjectType.ModerationAction,
            SubjectId = actionId,
            Payload = payload
        });

    public static Notification ChallengeCompleted(Guid recipientId, Guid challengeId, string payload) =>
        Created(new Notification(Guid.CreateVersion7(), recipientId, NotificationType.ChallengeCompleted)
        {
            SubjectType = NotificationSubjectType.Challenge,
            SubjectId = challengeId,
            Payload = payload
        });

    public static Notification FromActor(NotificationDraft draft) =>
        Created(new Notification(Guid.CreateVersion7(), draft.RecipientId, draft.Type)
        {
            ActorId = draft.ActorId,
            SubjectType = draft.Subject.Type,
            SubjectId = draft.Subject.Id,
            Payload = draft.Payload
        });

    public bool IsRead => ReadAtUtc is not null;

    public bool IsDirectedToItsActor => ActorId == RecipientId;

    public void MarkRead(DateTime readAtUtc) => ReadAtUtc ??= readAtUtc;

    private static Notification Created(Notification notification)
    {
        notification.Raise(new NotificationCreatedDomainEvent(notification.Id));

        return notification;
    }
}
