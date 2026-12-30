using System.Text.Json;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Abstractions;
using SocialService.Application.Feed.GetFeed;
using SocialService.Application.Notifications;
using SocialService.Application.Notifications.GetMyNotifications;
using Xunit;

namespace SocialService.Application.UnitTests.Moderation;

public sealed class GetMyNotificationsQueryHandlerTests
{
    private static readonly Guid Recipient = Guid.CreateVersion7();

    private readonly INotificationReader _reader = Substitute.For<INotificationReader>();
    private readonly GetMyNotificationsQueryHandler _handler;

    public GetMyNotificationsQueryHandlerTests() => _handler = new GetMyNotificationsQueryHandler(_reader);

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public async Task Handle_WithASizeOutOfRange_ReturnsSizeOutOfRange(int size)
    {
        Result<CursorPage<NotificationResponse>> result =
            await _handler.Handle(new GetMyNotificationsQuery(Recipient, null, size), CancellationToken.None);

        result.Error.Should().Be(NotificationErrors.SizeOutOfRange);
    }

    [Fact]
    public async Task Handle_WithAMalformedCursor_ReturnsCursorInvalid()
    {
        Result<CursorPage<NotificationResponse>> result =
            await _handler.Handle(new GetMyNotificationsQuery(Recipient, "nope", 20), CancellationToken.None);

        result.Error.Should().Be(NotificationErrors.CursorInvalid);
    }

    [Fact]
    public async Task Handle_WithMoreRowsThanTheSize_ReturnsTheLastIdAsCursor()
    {
        NotificationResponse[] rows = [Row(), Row(), Row()];
        _reader.ListAsync(Arg.Is<NotificationPageRequest>(request => request!.Take == 3), Arg.Any<CancellationToken>())
            .Returns(rows);

        Result<CursorPage<NotificationResponse>> result =
            await _handler.Handle(new GetMyNotificationsQuery(Recipient, null, 2), CancellationToken.None);

        result.Value.Items.Should().HaveCount(2);
        result.Value.NextCursor.Should().Be(rows[1].Id.ToString("N"));
    }

    [Fact]
    public async Task Handle_WithACursor_ReadsBeforeIt()
    {
        Guid before = Guid.CreateVersion7();
        _reader.ListAsync(Arg.Any<NotificationPageRequest>(), Arg.Any<CancellationToken>()).Returns([]);

        Result<CursorPage<NotificationResponse>> result =
            await _handler.Handle(new GetMyNotificationsQuery(Recipient, before.ToString("N"), 20), CancellationToken.None);

        result.Value.NextCursor.Should().BeNull();
        await _reader.Received(1).ListAsync(
            Arg.Is<NotificationPageRequest>(request => request!.Before == before && request.RecipientId == Recipient),
            Arg.Any<CancellationToken>());
    }

    private static NotificationResponse Row() =>
        new(Guid.CreateVersion7(), "ModerationDecision", null, "ModerationAction", Guid.CreateVersion7(),
            JsonDocument.Parse("{}").RootElement, DateTime.UtcNow, null);
}
