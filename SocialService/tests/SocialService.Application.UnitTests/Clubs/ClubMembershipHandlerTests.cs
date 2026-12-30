using SocialService.Application.Notifications;
using SocialService.Domain.Notifications;
using Common.Application.Abstractions;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Clubs;
using SocialService.Application.Clubs.AcceptClubInvitation;
using SocialService.Application.Clubs.InviteToClub;
using SocialService.Application.Clubs.JoinClub;
using SocialService.Application.Users;
using SocialService.Domain.Blocks;
using SocialService.Domain.Clubs;
using SocialService.Domain.Common;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.Application.UnitTests.Clubs;

public sealed class ClubMembershipHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Owner = Guid.CreateVersion7();
    private static readonly Guid Joiner = Guid.CreateVersion7();

    private readonly IDeletedUserRepository _deletedUsers = Substitute.For<IDeletedUserRepository>();
    private readonly IClubRepository _clubs = Substitute.For<IClubRepository>();
    private readonly IBlockRepository _blocks = Substitute.For<IBlockRepository>();
    private readonly ISocialProfileRepository _profiles = Substitute.For<ISocialProfileRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly Club _club;

    public ClubMembershipHandlerTests()
    {
        _clock.UtcNow.Returns(Now);
        _club = Club.Create(new ClubDraft("Montañeros", null, null, ClubVisibility.Public, ClubJoinPolicy.Open), Owner, Now).Value;
        _clubs.GetAsync(_club.Id, Arg.Any<CancellationToken>()).Returns(_club);
        _profiles.GetByUserIdAsync(Joiner, Arg.Any<CancellationToken>()).Returns(SocialProfile.Project(Joiner, ProfileVisibility.Public, Now));
    }

    [Fact]
    public async Task Join_AnOpenClub_ReturnsActiveAndSaves()
    {
        Result<JoinClubResponse> result = await JoinHandler().Handle(new JoinClubCommand(_club.Id, Joiner), CancellationToken.None);

        result.Value.Status.Should().Be("Active");
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Join_WhenAManagerBlockedYou_ReturnsJoinNotAllowedWithoutSaving()
    {
        ManagersBlock(Joiner);

        Result<JoinClubResponse> result = await JoinHandler().Handle(new JoinClubCommand(_club.Id, Joiner), CancellationToken.None);

        result.Error.Should().Be(ClubErrors.JoinNotAllowed);
        _club.MembershipOf(Joiner).Should().BeNull();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Join_AHiddenClub_ReturnsNotFound()
    {
        _club.Hide();

        Result<JoinClubResponse> result = await JoinHandler().Handle(new JoinClubCommand(_club.Id, Joiner), CancellationToken.None);

        result.Error.Should().Be(ClubErrors.NotFound);
    }

    [Fact]
    public async Task Invite_SomeoneWithABlockWithTheInviter_LooksLikeAnUnknownUser()
    {
        _blocks.ExistsBetweenAsync(Owner, Joiner, Arg.Any<CancellationToken>()).Returns(true);

        Result result = await InviteHandler().Handle(new InviteToClubCommand(_club.Id, Owner, Joiner), CancellationToken.None);

        result.Error.Should().Be(SocialErrors.UserNotFound);
        _club.MembershipOf(Joiner).Should().BeNull();
    }

    [Fact]
    public async Task Invite_SomeoneBlockedByAnotherManager_LooksLikeAnUnknownUser()
    {
        ManagersBlock(Joiner);

        Result result = await InviteHandler().Handle(new InviteToClubCommand(_club.Id, Owner, Joiner), CancellationToken.None);

        result.Error.Should().Be(SocialErrors.UserNotFound);
    }

    [Fact]
    public async Task Invite_AnUnknownUser_ReturnsUserNotFound()
    {
        Result result = await InviteHandler().Handle(
            new InviteToClubCommand(_club.Id, Owner, Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Should().Be(SocialErrors.UserNotFound);
    }

    [Fact]
    public async Task Invite_ByAPlainMember_ReturnsNotFound()
    {
        Guid member = Guid.CreateVersion7();
        _club.Join(member, Now);

        Result result = await InviteHandler().Handle(new InviteToClubCommand(_club.Id, member, Joiner), CancellationToken.None);

        result.Error.Should().Be(ClubErrors.NotFound);
    }

    [Fact]
    public async Task AcceptInvitation_AfterAManagerBlockedYou_ReturnsJoinNotAllowed()
    {
        _club.Invite(Owner, Joiner);
        ManagersBlock(Joiner);

        Result result = await new AcceptClubInvitationCommandHandler(Runner(), new ClubBlockGuard(_blocks))
            .Handle(new AcceptClubInvitationCommand(_club.Id, Joiner), CancellationToken.None);

        result.Error.Should().Be(ClubErrors.JoinNotAllowed);
        _club.IsActiveMember(Joiner).Should().BeFalse();
    }

    private void ManagersBlock(Guid user) =>
        _blocks.AnyBlockedByAsync(Arg.Any<IReadOnlyCollection<Guid>>(), user, Arg.Any<CancellationToken>()).Returns(true);

    private readonly INotificationRepository _notifications = Substitute.For<INotificationRepository>();

    private ClubChangeRunner Runner() => new(new ActiveAccountGuard(_deletedUsers), _clubs, _unitOfWork, _clock);

    private JoinClubCommandHandler JoinHandler() => new(Runner(), new ClubBlockGuard(_blocks), new Notifier(_notifications));

    private InviteToClubCommandHandler InviteHandler() =>
        new(Runner(), new ClubBlockGuard(_blocks), _profiles, _blocks, new Notifier(_notifications));
}
