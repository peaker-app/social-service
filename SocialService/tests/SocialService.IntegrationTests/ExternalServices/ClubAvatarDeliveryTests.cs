using FluentAssertions;
using SocialService.Infrastructure.ExternalServices.ClubAvatars;
using Xunit;

namespace SocialService.IntegrationTests.ExternalServices;

public sealed class ClubAvatarDeliveryTests
{
    [Fact]
    public void Sanitizing_StripsTheProfileAndOnlyUsesFlagsCloudinaryAccepts()
    {
        string transformation = ClubAvatarDelivery.Sanitizing().ToString();

        transformation.Should().Contain("fl_strip_profile");
        transformation.Should().NotContain("strip_exif");
    }
}
