using FluentAssertions;
using SocialService.Infrastructure.ExternalServices.ClubAvatars;
using Xunit;

namespace SocialService.IntegrationTests.ExternalServices;

public sealed class CloudinaryOptionsTests
{
    [Theory]
    [InlineData("", true)]
    [InlineData("00112233445566778899aabbccddeeff", true)]
    [InlineData("not-a-hex-key", false)]
    [InlineData("abc", false)]
    public void HasValidAuthTokenKey_AcceptsOnlyEmptyOrHexKeys(string key, bool expected)
    {
        new CloudinaryOptions { AuthTokenKey = key }.HasValidAuthTokenKey.Should().Be(expected);
    }
}
