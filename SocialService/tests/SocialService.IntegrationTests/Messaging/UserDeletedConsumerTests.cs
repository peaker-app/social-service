using Common.Contracts.Users;
using FluentAssertions;
using Xunit;

namespace SocialService.IntegrationTests.Messaging;

[Collection(nameof(SocialServiceCollection))]
public sealed class UserDeletedConsumerTests(SocialServiceApiFactory factory)
{
    [Fact]
    public async Task Consume_UserDeleted_WritesTheTombstone()
    {
        Guid userId = Guid.CreateVersion7();

        await factory.PublishUserDeletedAsync(NewMessage(userId));

        bool tombstoned = await factory.WaitForTombstoneAsync(userId);
        tombstoned.Should().BeTrue();
    }

    [Fact]
    public async Task Consume_SameMessageTwice_LeavesASingleTombstone()
    {
        Guid userId = Guid.CreateVersion7();
        UserDeleted message = NewMessage(userId);

        await factory.PublishUserDeletedAsync(message);
        await factory.WaitForTombstoneAsync(userId);
        await factory.PublishUserDeletedAsync(message);
        await Task.Delay(TimeSpan.FromSeconds(2));

        int tombstones = await factory.CountTombstonesAsync(userId);
        tombstones.Should().Be(1);
    }

    [Fact]
    public async Task Consume_TwoDistinctMessagesForTheSameUser_LeavesASingleTombstone()
    {
        Guid userId = Guid.CreateVersion7();

        await factory.PublishUserDeletedAsync(NewMessage(userId));
        await factory.WaitForTombstoneAsync(userId);
        await factory.PublishUserDeletedAsync(NewMessage(userId));
        await Task.Delay(TimeSpan.FromSeconds(2));

        int tombstones = await factory.CountTombstonesAsync(userId);
        tombstones.Should().Be(1);
    }

    private static UserDeleted NewMessage(Guid userId) => new()
    {
        MessageId = Guid.CreateVersion7(),
        OccurredAtUtc = DateTime.UtcNow,
        UserId = userId
    };
}
