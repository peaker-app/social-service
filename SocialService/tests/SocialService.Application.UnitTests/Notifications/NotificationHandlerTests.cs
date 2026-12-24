using System.Text.Json;
using Common.Application.Abstractions;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Abstractions;
using SocialService.Application.Notifications;
using SocialService.Application.Notifications.GetUnreadNotificationCount;
using SocialService.Application.Notifications.MarkNotificationRead;
using SocialService.Application.Notifications.MarkNotificationsRead;
using SocialService.Application.Notifications.PurgeExpiredNotifications;
using SocialService.Domain.Clubs;
using SocialService.Domain.Follows;
using SocialService.Domain.Notifications;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.Application.UnitTests.Notifications;

public sealed class NotificationHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Recipient = Guid.CreateVersion7();
    private static readonly Guid Actor = Guid.CreateVersion7();

    private readonly INotificationRepository _notifications = Substitute.For<INotificationRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();

    public NotificationHandlerTests()
    {
        _clock.UtcNow.Returns(Now);
        _notifications.ListSameAsync(Arg.Any<NotificationDraft>(), Arg.Any<CancellationToken>()).Returns([]);
    }

    [Theory]
    [InlineData(ProfileVisibility.Public, NotificationType.NewFollower)]
    [InlineData(ProfileVisibility.Private, NotificationType.FollowRequested)]
    public async Task Followed_NotifiesTheFolloweeWithTheRightType(ProfileVisibility visibility, NotificationType expected)
    {
        Follow follow = Follow.Request(new FollowDraft(Actor, SocialProfile.Project(Recipient, visibility, Now), Now)).Value;

        await new Notifier(_notifications).FollowedAsync(follow, CancellationToken.None);

        _notifications.Received(1).Add(Arg.Is<Notification>(notification =>
            notification!.RecipientId == Recipient && notification.ActorId == Actor && notification.Type == expected));
    }

    [Fact]
    public async Task Followed_ReplacesAnEarlierFollowNotificationOfEitherType()
    {
        Notification earlier = Notification.FromActor(new NotificationDraft(
            Recipient, NotificationType.NewFollower, Actor, new NotificationSubject(NotificationSubjectType.User, Actor), "{}"));
        _notifications.ListSameAsync(
                Arg.Is<NotificationDraft>(draft => draft!.Type == NotificationType.NewFollower), Arg.Any<CancellationToken>())
            .Returns([earlier]);
        Follow follow = Follow.Request(new FollowDraft(Actor, SocialProfile.Project(Recipient, ProfileVisibility.Private, Now), Now)).Value;

        await new Notifier(_notifications).FollowedAsync(follow, CancellationToken.None);

        _notifications.Received(1).Remove(earlier);
        _notifications.Received(1).Add(Arg.Is<Notification>(notification => notification! != earlier));
    }

    [Fact]
    public async Task JoinRequested_NotifiesEveryManagerExceptTheRequester()
    {
        Club club = Club.Create(new ClubDraft("Montañeros", null, null, ClubVisibility.Public, ClubJoinPolicy.Request), Recipient, Now).Value;

        await new Notifier(_notifications).JoinRequestedAsync(club, Actor, CancellationToken.None);

        _notifications.Received(1).Add(Arg.Is<Notification>(notification =>
            notification!.RecipientId == Recipient
            && notification.Type == NotificationType.ClubJoinRequested
            && notification.SubjectId == club.Id
            && JsonDocument.Parse(notification.Payload, default(JsonDocumentOptions)).RootElement.GetProperty("clubSlug").GetString() == club.Slug));
    }

    [Fact]
    public async Task Invited_ByOneselfIsNeverNotified()
    {
        Club club = Club.Create(new ClubDraft("Montañeros", null, null, ClubVisibility.Public, ClubJoinPolicy.Open), Actor, Now).Value;

        await new Notifier(_notifications).InvitedAsync(club, Actor, Actor, CancellationToken.None);

        _notifications.DidNotReceive().Add(Arg.Any<Notification>());
    }

    [Fact]
    public async Task MarkOne_ThatBelongsToSomeoneElse_IsNotFound()
    {
        Notification notification = Notification.ModerationDecision(Guid.CreateVersion7(), Guid.CreateVersion7(), "{}");
        _notifications.GetAsync(notification.Id, Arg.Any<CancellationToken>()).Returns(notification);

        Result result = await new MarkNotificationReadCommandHandler(_notifications, _unitOfWork, _clock)
            .Handle(new MarkNotificationReadCommand(Recipient, notification.Id), CancellationToken.None);

        result.Error.Should().Be(NotificationErrors.NotFound);
        notification.IsRead.Should().BeFalse();
    }

    [Fact]
    public async Task MarkOne_OwnNotification_MarksItRead()
    {
        Notification notification = Notification.ModerationDecision(Recipient, Guid.CreateVersion7(), "{}");
        _notifications.GetAsync(notification.Id, Arg.Any<CancellationToken>()).Returns(notification);

        Result result = await new MarkNotificationReadCommandHandler(_notifications, _unitOfWork, _clock)
            .Handle(new MarkNotificationReadCommand(Recipient, notification.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        notification.ReadAtUtc.Should().Be(Now);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MarkUpTo_MarksEveryUnreadOneReturned()
    {
        Notification first = Notification.ModerationDecision(Recipient, Guid.CreateVersion7(), "{}");
        Notification second = Notification.ModerationDecision(Recipient, Guid.CreateVersion7(), "{}");
        _notifications.ListUnreadUpToAsync(Recipient, second.Id, Arg.Any<CancellationToken>()).Returns([first, second]);

        await new MarkNotificationsReadCommandHandler(_notifications, _unitOfWork, _clock)
            .Handle(new MarkNotificationsReadCommand(Recipient, second.Id), CancellationToken.None);

        first.IsRead.Should().BeTrue();
        second.IsRead.Should().BeTrue();
    }

    [Fact]
    public async Task UnreadCount_ComesFromTheReader()
    {
        INotificationReader reader = Substitute.For<INotificationReader>();
        reader.CountUnreadAsync(Recipient, Arg.Any<CancellationToken>()).Returns(4);

        Result<UnreadNotificationCountResponse> result = await new GetUnreadNotificationCountQueryHandler(reader)
            .Handle(new GetUnreadNotificationCountQuery(Recipient), CancellationToken.None);

        result.Value.Count.Should().Be(4);
    }

    [Fact]
    public async Task Purge_PassesTheCutoffsThrough()
    {
        NotificationPurge purge = new(Now.AddDays(-90), Now.AddDays(-365), Now.AddDays(-730));
        _notifications.PurgeAsync(purge, Arg.Any<CancellationToken>()).Returns(3);

        Result<int> result = await new PurgeExpiredNotificationsCommandHandler(_notifications)
            .Handle(new PurgeExpiredNotificationsCommand(purge), CancellationToken.None);

        result.Value.Should().Be(3);
    }
}
