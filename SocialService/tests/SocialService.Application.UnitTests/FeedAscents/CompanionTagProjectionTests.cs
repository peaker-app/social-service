using Common.Application.Abstractions;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Abstractions;
using SocialService.Application.Challenges;
using SocialService.Application.FeedAscents;
using SocialService.Application.FeedAscents.ProjectAscentRegistered;
using SocialService.Application.FeedAscents.ProjectAscentUpdated;
using SocialService.Application.Notifications;
using SocialService.Domain.Challenges;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Notifications;
using Xunit;

namespace SocialService.Application.UnitTests.FeedAscents;

public sealed class CompanionTagProjectionTests
{
    private static readonly DateTime Registered = new(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid AscentId = Guid.CreateVersion7();
    private static readonly Guid Owner = Guid.CreateVersion7();
    private static readonly Guid Luis = Guid.CreateVersion7();
    private static readonly Guid Ana = Guid.CreateVersion7();

    private readonly IDeletedUserRepository _deletedUsers = Substitute.For<IDeletedUserRepository>();
    private readonly IFeedAscentRepository _ascents = Substitute.For<IFeedAscentRepository>();
    private readonly INotificationRepository _notifications = Substitute.For<INotificationRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    public CompanionTagProjectionTests()
    {
        _notifications.ListSameAsync(Arg.Any<NotificationDraft>(), Arg.Any<CancellationToken>()).Returns([]);
    }

    [Fact]
    public async Task Registered_ANewAscent_NotifiesEveryTagged()
    {
        await RegisteredHandler().Handle(new ProjectAscentRegisteredCommand(Registration(FeedVisibility.Public, Luis, Ana)), CancellationToken.None);

        NotifiedRecipients().Should().BeEquivalentTo([Luis, Ana]);
        _notifications.Received(2).Add(Arg.Is<Notification>(notification =>
            notification!.Type == NotificationType.CompanionTagged
            && notification.ActorId == Owner
            && notification.SubjectType == NotificationSubjectType.Ascent
            && notification.SubjectId == AscentId));
    }

    [Fact]
    public async Task Registered_AReplayOfAProjectedAscent_NotifiesNobody()
    {
        _ascents.GetAsync(AscentId, Arg.Any<CancellationToken>())
            .Returns(FeedAscent.FromRegistration(Registration(FeedVisibility.Public, Luis)));

        await RegisteredHandler().Handle(new ProjectAscentRegisteredCommand(Registration(FeedVisibility.Public, Luis)), CancellationToken.None);

        _notifications.DidNotReceive().Add(Arg.Any<Notification>());
    }

    [Fact]
    public async Task Updated_AddingSomeone_NotifiesOnlyTheNewcomer()
    {
        _ascents.GetAsync(AscentId, Arg.Any<CancellationToken>())
            .Returns(FeedAscent.FromRegistration(Registration(FeedVisibility.Public, Luis)));

        await UpdatedHandler().Handle(new ProjectAscentUpdatedCommand(Change(FeedVisibility.Public, Registered.AddMinutes(1), Luis, Ana)), CancellationToken.None);

        NotifiedRecipients().Should().Equal(Ana);
    }

    [Fact]
    public async Task Updated_BeforeTheRegistration_WaitsForItToNotify()
    {
        ProjectAscentUpdatedCommandHandler handler = UpdatedHandler();

        await handler.Handle(new ProjectAscentUpdatedCommand(Change(FeedVisibility.Public, Registered.AddMinutes(1), Luis)), CancellationToken.None);

        _notifications.DidNotReceive().Add(Arg.Any<Notification>());
    }

    [Fact]
    public async Task Registered_AfterAnEarlierUpdate_NotifiesTheTagged()
    {
        _ascents.GetAsync(AscentId, Arg.Any<CancellationToken>())
            .Returns(FeedAscent.FromChange(Change(FeedVisibility.Public, Registered.AddMinutes(1), Luis)));

        await RegisteredHandler().Handle(new ProjectAscentRegisteredCommand(Registration(FeedVisibility.Public, Luis)), CancellationToken.None);

        NotifiedRecipients().Should().Equal(Luis);
    }

    [Fact]
    public async Task Registered_ByADeletedAuthor_NotifiesNobody()
    {
        _deletedUsers.GetByUserIdAsync(Owner, Arg.Any<CancellationToken>()).Returns(DeletedUser.Project(Owner, Registered));

        await RegisteredHandler().Handle(new ProjectAscentRegisteredCommand(Registration(FeedVisibility.Public, Luis)), CancellationToken.None);

        _notifications.DidNotReceive().Add(Arg.Any<Notification>());
    }

    private ProjectAscentRegisteredCommandHandler RegisteredHandler() =>
        new(_deletedUsers, _ascents, new CompanionTagNotices(new Notifier(_notifications)), Awards(), _unitOfWork);

    private ProjectAscentUpdatedCommandHandler UpdatedHandler() =>
        new(_deletedUsers, _ascents, new CompanionTagNotices(new Notifier(_notifications)), Awards(), _unitOfWork);

    private ChallengeAwards Awards() =>
        new(
            Substitute.For<IChallengeParticipationRepository>(),
            Substitute.For<IChallengeRepository>(),
            Substitute.For<IChallengeBadgeRepository>(),
            new ChallengeProgressCalculator(Substitute.For<IChallengeAscentReader>()),
            new Notifier(_notifications),
            Substitute.For<IDateTimeProvider>());

    private IEnumerable<Guid> NotifiedRecipients() =>
        _notifications.ReceivedCalls()
            .Where(call => call.GetMethodInfo().Name == nameof(INotificationRepository.Add))
            .Select(call => ((Notification)call.GetArguments()[0]!).RecipientId);

    private static FeedAscentChange Change(FeedVisibility visibility, DateTime occurredAtUtc, params Guid[] companions) =>
        new(AscentId, Owner, Guid.CreateVersion7(), new DateOnly(2026, 7, 1), visibility, occurredAtUtc)
        {
            CompanionIds = companions
        };

    private static FeedAscentRegistration Registration(FeedVisibility visibility, params Guid[] companions) =>
        new(Change(visibility, Registered, companions), new FeedPeak(Guid.CreateVersion7(), "Aneto", 3404), Registered);
}
