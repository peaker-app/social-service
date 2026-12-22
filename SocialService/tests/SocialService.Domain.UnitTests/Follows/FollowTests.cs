using Common.Domain.Results;
using FluentAssertions;
using SocialService.Domain.Follows;
using SocialService.Domain.Follows.Events;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.Domain.UnitTests.Follows;

public sealed class FollowTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Request_ToAPublicProfile_IsAcceptedAtOnce()
    {
        Result<Follow> follow = Follow.Request(DraftTowards(ProfileVisibility.Public));

        follow.Value.Should().BeEquivalentTo(new { Status = FollowStatus.Accepted, AcceptedAtUtc = Now });
    }

    [Fact]
    public void Request_ToAPrivateProfile_StaysPending()
    {
        Result<Follow> follow = Follow.Request(DraftTowards(ProfileVisibility.Private));

        follow.Value.Should().BeEquivalentTo(new { Status = FollowStatus.Pending, AcceptedAtUtc = (DateTime?)null });
    }

    [Fact]
    public void Request_ToYourself_ReturnsSelfFollow()
    {
        SocialProfile self = SocialProfile.Project(Guid.CreateVersion7(), ProfileVisibility.Public, Now);

        Result<Follow> follow = Follow.Request(new FollowDraft(self.Id, self, Now));

        follow.Error.Should().Be(FollowErrors.SelfFollow);
    }

    [Fact]
    public void Accept_APendingRequest_StampsTheAcceptance()
    {
        Follow follow = Follow.Request(DraftTowards(ProfileVisibility.Private)).Value;
        DateTime acceptedAt = Now.AddHours(1);

        follow.Accept(acceptedAt);

        follow.Should().BeEquivalentTo(new { Status = FollowStatus.Accepted, AcceptedAtUtc = acceptedAt });
    }

    [Fact]
    public void Accept_AnAlreadyAcceptedFollow_KeepsTheOriginalAcceptance()
    {
        Follow follow = Follow.Request(DraftTowards(ProfileVisibility.Public)).Value;

        follow.Accept(Now.AddDays(1));

        follow.AcceptedAtUtc.Should().Be(Now);
    }

    [Fact]
    public void Request_ToAPublicProfile_RaisesFollowAccepted()
    {
        Follow follow = Follow.Request(DraftTowards(ProfileVisibility.Public)).Value;

        follow.DomainEvents.Should().ContainSingle().Which.Should()
            .Be(new FollowAcceptedDomainEvent(follow.FollowerId, follow.FolloweeId));
    }

    [Fact]
    public void Request_ToAPrivateProfile_RaisesNothingUntilAccepted()
    {
        Follow follow = Follow.Request(DraftTowards(ProfileVisibility.Private)).Value;

        follow.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Accept_APendingRequest_RaisesFollowAccepted()
    {
        Follow follow = Follow.Request(DraftTowards(ProfileVisibility.Private)).Value;

        follow.Accept(Now.AddHours(1));

        follow.DomainEvents.Should().ContainSingle().Which.Should()
            .Be(new FollowAcceptedDomainEvent(follow.FollowerId, follow.FolloweeId));
    }

    [Fact]
    public void Accept_AnAlreadyAcceptedFollow_RaisesNothingNew()
    {
        Follow follow = Follow.Request(DraftTowards(ProfileVisibility.Public)).Value;

        follow.Accept(Now.AddDays(1));

        follow.DomainEvents.Should().ContainSingle();
    }

    private static FollowDraft DraftTowards(ProfileVisibility visibility) =>
        new(Guid.CreateVersion7(), SocialProfile.Project(Guid.CreateVersion7(), visibility, Now), Now);
}
