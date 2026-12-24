using Common.Application.Abstractions;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Profiles.ApplyProfileUpdate;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.Application.UnitTests.Profiles;

public sealed class ApplyProfileUpdateCommandHandlerTests
{
    private static readonly DateTime Earlier = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = Earlier.AddMinutes(5);

    private readonly IDeletedUserRepository _deletedUsers = Substitute.For<IDeletedUserRepository>();
    private readonly ISocialProfileRepository _profiles = Substitute.For<ISocialProfileRepository>();
    private readonly IFollowRepository _follows = Substitute.For<IFollowRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ApplyProfileUpdateCommandHandler _handler;

    public ApplyProfileUpdateCommandHandlerTests()
    {
        IDateTimeProvider clock = Substitute.For<IDateTimeProvider>();
        clock.UtcNow.Returns(Later);
        _handler = new ApplyProfileUpdateCommandHandler(_deletedUsers, _profiles, _follows, _unitOfWork, clock);
    }

    [Fact]
    public async Task Handle_ForAnUnknownProfile_ProjectsIt()
    {
        Guid userId = Guid.CreateVersion7();

        await _handler.Handle(new ApplyProfileUpdateCommand(userId, new ProfileSnapshot(ProfileVisibility.Private, null, Earlier)), CancellationToken.None);

        _profiles.Received(1).Add(Arg.Is<SocialProfile>(profile =>
            profile!.Id == userId && profile.Visibility == ProfileVisibility.Private));
    }

    [Fact]
    public async Task Handle_WhenTheProfileBecomesPublic_AcceptsEveryPendingRequest()
    {
        SocialProfile profile = SocialProfile.Project(Guid.CreateVersion7(), ProfileVisibility.Private, Earlier);
        Follow pending = Follow.Request(new FollowDraft(Guid.CreateVersion7(), profile, Earlier)).Value;
        _profiles.GetByUserIdAsync(profile.Id, Arg.Any<CancellationToken>()).Returns(profile);
        _follows.ListPendingForFolloweeAsync(profile.Id, Arg.Any<CancellationToken>()).Returns([pending]);

        await _handler.Handle(new ApplyProfileUpdateCommand(profile.Id, new ProfileSnapshot(ProfileVisibility.Public, null, Later)), CancellationToken.None);

        pending.IsAccepted.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_ForADeletedUser_DoesNotProjectTheProfileAgain()
    {
        Guid userId = Guid.CreateVersion7();
        _deletedUsers.GetByUserIdAsync(userId, Arg.Any<CancellationToken>()).Returns(DeletedUser.Project(userId, Earlier));

        await _handler.Handle(new ApplyProfileUpdateCommand(userId, new ProfileSnapshot(ProfileVisibility.Public, null, Later)), CancellationToken.None);

        _profiles.DidNotReceive().Add(Arg.Any<SocialProfile>());
    }
}
