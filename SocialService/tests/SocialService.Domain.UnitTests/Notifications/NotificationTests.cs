using FluentAssertions;
using SocialService.Domain.Notifications;
using Xunit;

namespace SocialService.Domain.UnitTests.Notifications;

public sealed class NotificationTests
{
    private static readonly DateTime Now = new(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Recipient = Guid.CreateVersion7();
    private static readonly Guid Actor = Guid.CreateVersion7();

    [Fact]
    public void FromActor_CarriesTheDraftAndStartsUnread()
    {
        Guid ascentId = Guid.CreateVersion7();

        Notification notification = Notification.FromActor(new NotificationDraft(
            Recipient, NotificationType.KudoReceived, Actor, new NotificationSubject(NotificationSubjectType.Ascent, ascentId), "{\"peakName\":\"Aneto\"}"));

        notification.Should().BeEquivalentTo(new
        {
            RecipientId = Recipient,
            Type = NotificationType.KudoReceived,
            ActorId = (Guid?)Actor,
            SubjectType = NotificationSubjectType.Ascent,
            SubjectId = ascentId,
            Payload = "{\"peakName\":\"Aneto\"}",
            IsRead = false,
            IsDirectedToItsActor = false
        });
    }

    [Fact]
    public void MarkRead_KeepsTheFirstReadingTime()
    {
        Notification notification = Notification.FromActor(new NotificationDraft(
            Recipient, NotificationType.NewFollower, Actor, new NotificationSubject(NotificationSubjectType.User, Actor), "{}"));

        notification.MarkRead(Now);
        notification.MarkRead(Now.AddHours(1));

        notification.ReadAtUtc.Should().Be(Now);
        notification.IsRead.Should().BeTrue();
    }

    [Fact]
    public void IsDirectedToItsActor_WhenRecipientAndActorMatch()
    {
        Notification notification = Notification.FromActor(new NotificationDraft(
            Actor, NotificationType.NewFollower, Actor, new NotificationSubject(NotificationSubjectType.User, Actor), "{}"));

        notification.IsDirectedToItsActor.Should().BeTrue();
    }

    [Fact]
    public void ModerationDecision_HasNoActor()
    {
        Notification notification = Notification.ModerationDecision(Recipient, Guid.CreateVersion7(), "{}");

        notification.ActorId.Should().BeNull();
        notification.Type.Should().Be(NotificationType.ModerationDecision);
    }
}
