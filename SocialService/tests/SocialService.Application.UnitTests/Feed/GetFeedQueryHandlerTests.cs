using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Abstractions;
using SocialService.Application.Feed.GetFeed;
using SocialService.Domain.Common;
using Xunit;

namespace SocialService.Application.UnitTests.Feed;

public sealed class GetFeedQueryHandlerTests
{
    private static readonly Guid Viewer = Guid.CreateVersion7();
    private static readonly DateTime Now = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);

    private readonly IFeedReader _reader = Substitute.For<IFeedReader>();
    private readonly GetFeedQueryHandler _handler;

    public GetFeedQueryHandlerTests() => _handler = new GetFeedQueryHandler(_reader);

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public async Task Handle_WithASizeOutOfRange_ReturnsFeedSizeOutOfRange(int size)
    {
        Result<CursorPage<FeedItemResponse>> result = await _handler.Handle(new GetFeedQuery(Viewer, null, size), CancellationToken.None);

        result.Error.Should().Be(SocialErrors.FeedSizeOutOfRange);
    }

    [Fact]
    public async Task Handle_WithAMalformedCursor_ReturnsFeedCursorInvalid()
    {
        Result<CursorPage<FeedItemResponse>> result =
            await _handler.Handle(new GetFeedQuery(Viewer, "%%%", 20), CancellationToken.None);

        result.Error.Should().Be(SocialErrors.FeedCursorInvalid);
    }

    [Fact]
    public async Task Handle_WithMoreRowsThanTheSize_ReturnsAPageAndTheCursorOfItsLastItem()
    {
        FeedItemResponse[] rows = [Item(Now), Item(Now.AddMinutes(-1)), Item(Now.AddMinutes(-2))];
        _reader.ListAsync(Arg.Any<FeedPageRequest>(), Arg.Any<CancellationToken>()).Returns(rows);

        Result<CursorPage<FeedItemResponse>> result = await _handler.Handle(new GetFeedQuery(Viewer, null, 2), CancellationToken.None);

        result.Value.Items.Should().HaveCount(2);
        FeedCursor.TryParse(result.Value.NextCursor!, out FeedCursor? cursor).Should().BeTrue();
        cursor.Should().Be(new FeedCursor(rows[1].RegisteredAtUtc, rows[1].AscentId));
        await _reader.Received(1).ListAsync(
            Arg.Is<FeedPageRequest>(request => request != null && request.Take == 3 && request.ViewerId == Viewer), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_OnTheLastPage_HasNoNextCursor()
    {
        _reader.ListAsync(Arg.Any<FeedPageRequest>(), Arg.Any<CancellationToken>()).Returns([Item(Now)]);

        Result<CursorPage<FeedItemResponse>> result = await _handler.Handle(new GetFeedQuery(Viewer, null, 20), CancellationToken.None);

        result.Value.NextCursor.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WithAValidCursor_ReadsAfterIt()
    {
        FeedCursor cursor = new(Now, Guid.CreateVersion7());
        _reader.ListAsync(Arg.Any<FeedPageRequest>(), Arg.Any<CancellationToken>()).Returns([]);

        await _handler.Handle(new GetFeedQuery(Viewer, cursor.Encode(), 20), CancellationToken.None);

        await _reader.Received(1).ListAsync(
            Arg.Is<FeedPageRequest>(request => request != null && request.After == cursor), Arg.Any<CancellationToken>());
    }

    private static FeedItemResponse Item(DateTime registeredAtUtc) =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "Aneto", 3404,
            new DateOnly(2026, 7, 1), "Public", registeredAtUtc, 0, 0, false, []);
}
