using Common.Application.Abstractions;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Blocks.BlockUser;
using SocialService.Application.Users;
using SocialService.Domain.Blocks;
using SocialService.Domain.Common;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.Application.UnitTests.Blocks;

public sealed class BlockUserCommandHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid BlockerId = Guid.CreateVersion7();

    private readonly IDeletedUserRepository _deletedUsers = Substitute.For<IDeletedUserRepository>();
    private readonly ISocialProfileRepository _profiles = Substitute.For<ISocialProfileRepository>();
    private readonly IBlockRepository _blocks = Substitute.For<IBlockRepository>();
    private readonly IFollowRepository _follows = Substitute.For<IFollowRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly BlockUserCommandHandler _handler;

    public BlockUserCommandHandlerTests()
    {
        IDateTimeProvider clock = Substitute.For<IDateTimeProvider>();
        clock.UtcNow.Returns(Now);
        _follows.ListBetweenAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Follow>());
        _handler = new BlockUserCommandHandler(
            new ActiveAccountGuard(_deletedUsers), _profiles, _blocks, _follows, _unitOfWork, clock);
    }

    [Fact]
    public async Task Handle_AKnownProfile_BlocksAndReturnsTheBlockedUser()
    {
        SocialProfile target = SeedProfile();

        Result<BlockResponse> result = await Block(target.Id);

        result.Value.Should().Be(new BlockResponse(target.Id, Now));
        _blocks.Received(1).Add(Arg.Is<Block>(block => block!.BlockerId == BlockerId && block.BlockedId == target.Id));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithFollowsInBothDirections_RemovesThemAll()
    {
        SocialProfile target = SeedProfile();
        SocialProfile blocker = SocialProfile.Project(BlockerId, ProfileVisibility.Public, Now);
        Follow outgoing = Follow.Request(new FollowDraft(BlockerId, target, Now)).Value;
        Follow incoming = Follow.Request(new FollowDraft(target.Id, blocker, Now)).Value;
        _follows.ListBetweenAsync(BlockerId, target.Id, Arg.Any<CancellationToken>()).Returns([outgoing, incoming]);

        await Block(target.Id);

        _follows.Received(1).Remove(outgoing);
        _follows.Received(1).Remove(incoming);
    }

    [Fact]
    public async Task Handle_TowardsYourself_ReturnsSelf()
    {
        _profiles.GetByUserIdAsync(BlockerId, Arg.Any<CancellationToken>())
            .Returns(SocialProfile.Project(BlockerId, ProfileVisibility.Public, Now));

        Result<BlockResponse> result = await Block(BlockerId);

        result.Error.Should().Be(BlockErrors.Self);
    }

    [Fact]
    public async Task Handle_AnUnknownProfile_ReturnsUserNotFound()
    {
        Result<BlockResponse> result = await Block(Guid.CreateVersion7());

        result.Error.Should().Be(SocialErrors.UserNotFound);
    }

    [Fact]
    public async Task Handle_AlreadyBlocked_ReturnsAlreadyExists()
    {
        SocialProfile target = SeedProfile();
        _blocks.GetAsync(BlockerId, target.Id, Arg.Any<CancellationToken>())
            .Returns(Domain.Blocks.Block.Create(BlockerId, target.Id, Now).Value);

        Result<BlockResponse> result = await Block(target.Id);

        result.Error.Should().Be(BlockErrors.AlreadyExists);
        _blocks.DidNotReceive().Add(Arg.Any<Block>());
    }

    [Fact]
    public async Task Handle_FromADeletedAccount_ReturnsAccountDeleted()
    {
        _deletedUsers.GetByUserIdAsync(BlockerId, Arg.Any<CancellationToken>()).Returns(DeletedUser.Project(BlockerId, Now));

        Result<BlockResponse> result = await Block(SeedProfile().Id);

        result.Error.Should().Be(SocialErrors.AccountDeleted);
    }

    private SocialProfile SeedProfile()
    {
        SocialProfile profile = SocialProfile.Project(Guid.CreateVersion7(), ProfileVisibility.Private, Now);
        _profiles.GetByUserIdAsync(profile.Id, Arg.Any<CancellationToken>()).Returns(profile);

        return profile;
    }

    private Task<Result<BlockResponse>> Block(Guid blockedId) =>
        _handler.Handle(new BlockUserCommand(BlockerId, blockedId), CancellationToken.None);
}
