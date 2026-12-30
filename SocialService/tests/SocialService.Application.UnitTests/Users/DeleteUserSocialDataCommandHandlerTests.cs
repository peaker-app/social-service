using Common.Application.Abstractions;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Users.DeleteUserSocialData;
using SocialService.Domain.Blocks;
using SocialService.Domain.Challenges;
using SocialService.Domain.Clubs;
using SocialService.Domain.Comments;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Kudos;
using SocialService.Domain.Follows;
using SocialService.Domain.Moderation;
using SocialService.Domain.Notifications;
using SocialService.Domain.Profiles;
using SocialService.Domain.PushDevices;
using SocialService.Domain.Suggestions;
using Xunit;

namespace SocialService.Application.UnitTests.Users;

public sealed class DeleteUserSocialDataCommandHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);

    private readonly IDeletedUserRepository _repository = Substitute.For<IDeletedUserRepository>();
    private readonly ISocialProfileRepository _profiles = Substitute.For<ISocialProfileRepository>();
    private readonly IFollowRepository _follows = Substitute.For<IFollowRepository>();
    private readonly IBlockRepository _blocks = Substitute.For<IBlockRepository>();
    private readonly IFeedAscentRepository _feedAscents = Substitute.For<IFeedAscentRepository>();
    private readonly IKudoRepository _kudos = Substitute.For<IKudoRepository>();
    private readonly ICommentRepository _comments = Substitute.For<ICommentRepository>();
    private readonly IClubRepository _clubs = Substitute.For<IClubRepository>();
    private readonly IReportRepository _reports = Substitute.For<IReportRepository>();
    private readonly INotificationRepository _notifications = Substitute.For<INotificationRepository>();
    private readonly ISuggestionDismissalRepository _dismissals = Substitute.For<ISuggestionDismissalRepository>();
    private readonly ISuggestionOptOutRepository _optOuts = Substitute.For<ISuggestionOptOutRepository>();
    private readonly IChallengeParticipationRepository _participations = Substitute.For<IChallengeParticipationRepository>();
    private readonly IChallengeBadgeRepository _badges = Substitute.For<IChallengeBadgeRepository>();
    private readonly IPushDeviceRepository _pushDevices = Substitute.For<IPushDeviceRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly DeleteUserSocialDataCommandHandler _handler;

    public DeleteUserSocialDataCommandHandlerTests()
    {
        IDateTimeProvider clock = Substitute.For<IDateTimeProvider>();
        clock.UtcNow.Returns(Now);
        _follows.ListInvolvingAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<Follow>());
        _blocks.ListInvolvingAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<Block>());
        _feedAscents.ListByUserAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<FeedAscent>());
        _feedAscents.ListTaggingAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<FeedAscent>());
        _kudos.ListGivenByAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<Kudo>());
        _comments.ListWrittenByAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<Comment>());
        _clubs.ListWithMembershipOfAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<Club>());
        _reports.ListFiledByAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<Report>());
        _notifications.ListForRecipientAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Notification>());
        _dismissals.ListInvolvingAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<SuggestionDismissal>());
        _handler = new DeleteUserSocialDataCommandHandler(
            _repository, _profiles, _follows, _blocks, _feedAscents, _kudos, _comments, _clubs, _reports, _notifications, _dismissals, _optOuts, _participations, _badges, _pushDevices, _unitOfWork, clock);
    }

    [Fact]
    public async Task Handle_RemovesThePushDevicesOfTheUser()
    {
        Guid userId = Guid.CreateVersion7();
        PushDevice device = PushDevice.Register(new PushDeviceRegistration(Guid.CreateVersion7(), userId, "token", PushPlatform.Android, "es"));
        _pushDevices.ListForUserAsync(userId, Arg.Any<CancellationToken>()).Returns([device]);

        await _handler.Handle(new DeleteUserSocialDataCommand(userId), CancellationToken.None);

        _pushDevices.Received(1).Remove(device);
    }

    [Fact]
    public async Task Handle_ForAUserWithoutTombstone_WritesTheTombstone()
    {
        Guid userId = Guid.CreateVersion7();

        Result result = await _handler.Handle(new DeleteUserSocialDataCommand(userId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _repository.Received(1).Add(Arg.Is<DeletedUser>(tombstone =>
            tombstone!.Id == userId && tombstone.DeletedAtUtc == Now));
    }

    [Fact]
    public async Task Handle_ForAnAlreadyTombstonedUser_DoesNotWriteASecondTombstone()
    {
        Guid userId = Guid.CreateVersion7();
        _repository.GetByUserIdAsync(userId, Arg.Any<CancellationToken>()).Returns(DeletedUser.Project(userId, Now));

        await _handler.Handle(new DeleteUserSocialDataCommand(userId), CancellationToken.None);

        _repository.DidNotReceive().Add(Arg.Any<DeletedUser>());
    }

    [Fact]
    public async Task Handle_RemovesEveryFollowInvolvingTheUser()
    {
        Guid userId = Guid.CreateVersion7();
        SocialProfile target = SocialProfile.Project(Guid.CreateVersion7(), ProfileVisibility.Public, Now);
        Follow follow = Follow.Request(new FollowDraft(userId, target, Now)).Value;
        _follows.ListInvolvingAsync(userId, Arg.Any<CancellationToken>()).Returns([follow]);

        await _handler.Handle(new DeleteUserSocialDataCommand(userId), CancellationToken.None);

        _follows.Received(1).Remove(follow);
    }

    [Fact]
    public async Task Handle_RemovesEveryBlockInvolvingTheUser()
    {
        Guid userId = Guid.CreateVersion7();
        Block made = Block.Create(userId, Guid.CreateVersion7(), Now).Value;
        Block received = Block.Create(Guid.CreateVersion7(), userId, Now).Value;
        _blocks.ListInvolvingAsync(userId, Arg.Any<CancellationToken>()).Returns([made, received]);

        await _handler.Handle(new DeleteUserSocialDataCommand(userId), CancellationToken.None);

        _blocks.Received(1).Remove(made);
        _blocks.Received(1).Remove(received);
    }

    [Fact]
    public async Task Handle_RemovesTheProjectedProfile()
    {
        SocialProfile profile = SocialProfile.Project(Guid.CreateVersion7(), ProfileVisibility.Public, Now);
        _profiles.GetByUserIdAsync(profile.Id, Arg.Any<CancellationToken>()).Returns(profile);

        await _handler.Handle(new DeleteUserSocialDataCommand(profile.Id), CancellationToken.None);

        _profiles.Received(1).Remove(profile);
    }

    [Fact]
    public async Task Handle_TombstonesTheUserFeedAscents()
    {
        Guid userId = Guid.CreateVersion7();
        FeedAscent ascent = FeedAscent.FromChange(new FeedAscentChange(
            Guid.CreateVersion7(), userId, Guid.CreateVersion7(), new DateOnly(2026, 7, 1), FeedVisibility.Public, Now));
        _feedAscents.ListByUserAsync(userId, Arg.Any<CancellationToken>()).Returns([ascent]);

        await _handler.Handle(new DeleteUserSocialDataCommand(userId), CancellationToken.None);

        ascent.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_RemovesTheUserFromTheAscentsTheyAreTaggedIn()
    {
        Guid userId = Guid.CreateVersion7();
        Guid other = Guid.CreateVersion7();
        FeedAscent ascent = FeedAscent.FromChange(new FeedAscentChange(
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), new DateOnly(2026, 7, 1), FeedVisibility.Public, Now)
        {
            CompanionIds = [userId, other]
        });
        _feedAscents.ListTaggingAsync(userId, Arg.Any<CancellationToken>()).Returns([ascent]);

        await _handler.Handle(new DeleteUserSocialDataCommand(userId), CancellationToken.None);

        ascent.CompanionIds.Should().Equal(other);
    }

    [Fact]
    public async Task Handle_ForgetsTheReporterButKeepsTheReport()
    {
        Guid userId = Guid.CreateVersion7();
        Report report = Report.FromUser(new UserReportDraft(
            userId, new ModerationTarget(ModerationTargetType.Profile, Guid.CreateVersion7()), Guid.CreateVersion7(),
            ReportReason.Spam, null)).Value;
        _reports.ListFiledByAsync(userId, Arg.Any<CancellationToken>()).Returns([report]);

        await _handler.Handle(new DeleteUserSocialDataCommand(userId), CancellationToken.None);

        report.ReporterId.Should().BeNull();
    }

    [Fact]
    public async Task Handle_RemovesTheNotificationsOfTheUser()
    {
        Guid userId = Guid.CreateVersion7();
        Notification notification = Notification.ModerationDecision(userId, Guid.CreateVersion7(), "{}");
        _notifications.ListForRecipientAsync(userId, Arg.Any<CancellationToken>()).Returns([notification]);

        await _handler.Handle(new DeleteUserSocialDataCommand(userId), CancellationToken.None);

        _notifications.Received(1).Remove(notification);
    }

    [Fact]
    public async Task Handle_RemovesEveryCommentTheUserWrote()
    {
        Guid userId = Guid.CreateVersion7();
        Comment written = Comment.Write(new CommentDraft(Guid.CreateVersion7(), userId, "Buena vía")).Value;
        _comments.ListWrittenByAsync(userId, Arg.Any<CancellationToken>()).Returns([written]);

        await _handler.Handle(new DeleteUserSocialDataCommand(userId), CancellationToken.None);

        _comments.Received(1).Remove(written);
    }

    [Fact]
    public async Task Handle_RemovesTheDismissalsInBothDirectionsAndTheOptOut()
    {
        Guid userId = Guid.CreateVersion7();
        SuggestionDismissal mine = SuggestionDismissal.Dismiss(new SuggestionDismissalDraft(userId, Guid.CreateVersion7(), Now)).Value;
        SuggestionDismissal theirs = SuggestionDismissal.Dismiss(new SuggestionDismissalDraft(Guid.CreateVersion7(), userId, Now)).Value;
        SuggestionOptOut optOut = SuggestionOptOut.Record(userId, Now);
        _dismissals.ListInvolvingAsync(userId, Arg.Any<CancellationToken>()).Returns([mine, theirs]);
        _optOuts.GetAsync(userId, Arg.Any<CancellationToken>()).Returns(optOut);

        await _handler.Handle(new DeleteUserSocialDataCommand(userId), CancellationToken.None);

        _dismissals.Received(1).Remove(mine);
        _dismissals.Received(1).Remove(theirs);
        _optOuts.Received(1).Remove(optOut);
    }
}
