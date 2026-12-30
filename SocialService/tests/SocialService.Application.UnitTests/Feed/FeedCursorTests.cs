using FluentAssertions;
using SocialService.Application.Feed.GetFeed;
using Xunit;

namespace SocialService.Application.UnitTests.Feed;

public sealed class FeedCursorTests
{
    [Fact]
    public void Encode_ThenParse_RoundTripsTheInstantAndTheId()
    {
        FeedCursor cursor = new(new DateTime(2026, 12, 22, 10, 30, 15, 123, DateTimeKind.Utc).AddTicks(4567), Guid.CreateVersion7());

        bool parsed = FeedCursor.TryParse(cursor.Encode(), out FeedCursor? decoded);

        parsed.Should().BeTrue();
        decoded.Should().Be(cursor);
    }

    [Theory]
    [InlineData("not base64 at all!")]
    [InlineData("bm9zZXBhcmF0b3I")]
    [InlineData("MjAyNi0xMi0yMnxub3QtYS1ndWlk")]
    public void TryParse_Malformed_Fails(string encoded) =>
        FeedCursor.TryParse(encoded, out _).Should().BeFalse();
}
