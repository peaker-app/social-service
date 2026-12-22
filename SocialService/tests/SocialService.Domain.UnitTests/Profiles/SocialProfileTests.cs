using FluentAssertions;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.Domain.UnitTests.Profiles;

public sealed class SocialProfileTests
{
    private static readonly DateTime Earlier = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = Earlier.AddMinutes(5);

    [Fact]
    public void Apply_PrivateToPublic_ReportsThatTheProfileBecamePublic()
    {
        SocialProfile profile = SocialProfile.Project(Guid.CreateVersion7(), ProfileVisibility.Private, Earlier);

        bool becamePublic = profile.Apply(ProfileVisibility.Public, Later);

        becamePublic.Should().BeTrue();
    }

    [Fact]
    public void Apply_PublicToPrivate_DoesNotReportAnOpening()
    {
        SocialProfile profile = SocialProfile.Project(Guid.CreateVersion7(), ProfileVisibility.Public, Earlier);

        bool becamePublic = profile.Apply(ProfileVisibility.Private, Later);

        becamePublic.Should().BeFalse();
        profile.Visibility.Should().Be(ProfileVisibility.Private);
    }

    [Fact]
    public void Apply_AnEventOlderThanTheLastApplied_IsIgnored()
    {
        SocialProfile profile = SocialProfile.Project(Guid.CreateVersion7(), ProfileVisibility.Private, Later);

        profile.Apply(ProfileVisibility.Public, Earlier);

        profile.Visibility.Should().Be(ProfileVisibility.Private);
    }
}
