using SocialService.Application.Notifications;
using SocialService.Domain.Notifications;
using Common.Application.Abstractions;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Follows.FollowUser;
using SocialService.Application.Users;
using SocialService.Domain.Blocks;
using SocialService.Domain.Common;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.Application.UnitTests.Follows;

public sealed class FollowUserCommandHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid FollowerId = Guid.CreateVersion7();

    private readonly IDeletedUserRepository _deletedUsers = Substitute.For<IDeletedUserRepository>();
    private readonly ISocialProfileRepository _profiles = Substitute.For<ISocialProfileRepository>();
    private readonly IFollowRepository _follows = Substitute.For<IFollowRepository>();
    private readonly IBlockRepository _blocks = Substitute.For<IBlockRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly INotificationRepository _notifications = Substitute.For<INotificationRepository>();
    private readonly FollowUserCommandHandler _handler;

    public FollowUserCommandHandlerTests()
    {
        IDateTimeProvider clock = Substitute.For<IDateTimeProvider>();
        clock.UtcNow.Returns(Now);
        _handler = new FollowUserCommandHandler(
            new ActiveAccountGuard(_deletedUsers), _profiles, _blocks, _follows, new Notifier(_notifications), _unitOfWork, clock);
    }

    [Fact]
    public async Task Handle_TowardsAPublicProfile_ReturnsFollowing()
    {
        Guid followeeId = SeedProfile(ProfileVisibility.Public);

        Result<FollowResultResponse> result = await Follow(followeeId);

        result.Value.Should().Be(new FollowResultResponse(followeeId, FollowResultResponse.Following));
    }

    [Fact]
    public async Task Handle_TowardsAPrivateProfile_ReturnsRequested()
    {
        Guid followeeId = SeedProfile(ProfileVisibility.Private);

        Result<FollowResultResponse> result = await Follow(followeeId);

        result.Value.Status.Should().Be(FollowResultResponse.Requested);
    }

    [Fact]
    public async Task Handle_WithABlockInEitherDirection_ReturnsUserNotFoundWithoutPersisting()
    {
        Guid followeeId = SeedProfile(ProfileVisibility.Public);
        _blocks.ExistsBetweenAsync(FollowerId, followeeId, Arg.Any<CancellationToken>()).Returns(true);

        Result<FollowResultResponse> result = await Follow(followeeId);

        result.Error.Should().Be(SocialErrors.UserNotFound);
        _follows.DidNotReceive().Add(Arg.Any<Follow>());
    }

    [Fact]
    public async Task Handle_TowardsAnUnknownProfile_ReturnsUserNotFound()
    {
        Result<FollowResultResponse> result = await Follow(Guid.CreateVersion7());

        result.Error.Should().Be(SocialErrors.UserNotFound);
    }

    [Fact]
    public async Task Handle_WhenTheFollowerAccountWasDeleted_ReturnsAccountDeleted()
    {
        Guid followeeId = SeedProfile(ProfileVisibility.Public);
        _deletedUsers.GetByUserIdAsync(FollowerId, Arg.Any<CancellationToken>()).Returns(DeletedUser.Project(FollowerId, Now));

        Result<FollowResultResponse> result = await Follow(followeeId);

        result.Error.Should().Be(SocialErrors.AccountDeleted);
    }

    [Fact]
    public async Task Handle_WhenTheRelationAlreadyExists_ReturnsAlreadyExists()
    {
        Guid followeeId = SeedProfile(ProfileVisibility.Public);
        _follows.GetAsync(FollowerId, followeeId, Arg.Any<CancellationToken>())
            .Returns(Domain.Follows.Follow.Request(new FollowDraft(FollowerId, Profile(followeeId, ProfileVisibility.Public), Now)).Value);

        Result<FollowResultResponse> result = await Follow(followeeId);

        result.Error.Should().Be(FollowErrors.AlreadyExists);
    }

    [Fact]
    public async Task Handle_TowardsAPrivateProfileWithTheLimitOfPendingRequests_ReturnsPendingLimitReached()
    {
        Guid followeeId = SeedProfile(ProfileVisibility.Private);
        _follows.CountPendingSentAsync(FollowerId, Arg.Any<CancellationToken>())
            .Returns(Domain.Follows.Follow.MaxPendingRequestsSent);

        Result<FollowResultResponse> result = await Follow(followeeId);

        result.Error.Should().Be(FollowErrors.PendingLimitReached);
    }

    [Fact]
    public async Task Handle_TowardsAPublicProfileWithTheLimitOfPendingRequests_StillFollows()
    {
        Guid followeeId = SeedProfile(ProfileVisibility.Public);
        _follows.CountPendingSentAsync(FollowerId, Arg.Any<CancellationToken>())
            .Returns(Domain.Follows.Follow.MaxPendingRequestsSent);

        Result<FollowResultResponse> result = await Follow(followeeId);

        result.IsSuccess.Should().BeTrue();
    }

    private Task<Result<FollowResultResponse>> Follow(Guid followeeId) =>
        _handler.Handle(new FollowUserCommand(FollowerId, followeeId), CancellationToken.None);

    private Guid SeedProfile(ProfileVisibility visibility)
    {
        Guid followeeId = Guid.CreateVersion7();
        _profiles.GetByUserIdAsync(followeeId, Arg.Any<CancellationToken>()).Returns(Profile(followeeId, visibility));

        return followeeId;
    }

    private static SocialProfile Profile(Guid userId, ProfileVisibility visibility) =>
        SocialProfile.Project(userId, visibility, Now);
}
