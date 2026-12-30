using System.Net;
using System.Net.Http.Json;
using Common.Contracts.Users;
using FluentAssertions;
using SocialService.Domain.Profiles;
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

    [Fact]
    public async Task Consume_UserDeleted_RemovesTheFollowsInBothDirections()
    {
        Guid userId = Guid.CreateVersion7();
        Guid other = Guid.CreateVersion7();
        await factory.SeedProfileAsync(userId, ProfileVisibility.Public);
        await factory.SeedProfileAsync(other, ProfileVisibility.Public);
        (await factory.CreateAuthenticatedClient(userId).PostAsJsonAsync("/api/social/follows", new { userId = other })).EnsureSuccessStatusCode();
        (await factory.CreateAuthenticatedClient(other).PostAsJsonAsync("/api/social/follows", new { userId })).EnsureSuccessStatusCode();

        await factory.PublishUserDeletedAsync(NewMessage(userId));
        await factory.WaitForTombstoneAsync(userId);

        int remaining = await factory.CountFollowsAsync(userId, other) + await factory.CountFollowsAsync(other, userId);
        remaining.Should().Be(0);
    }

    [Fact]
    public async Task Consume_UserDeleted_RemovesTheBlocksInBothDirections()
    {
        Guid userId = Guid.CreateVersion7();
        Guid other = Guid.CreateVersion7();
        Guid third = Guid.CreateVersion7();
        await factory.SeedProfileAsync(userId, ProfileVisibility.Public);
        await factory.SeedProfileAsync(other, ProfileVisibility.Public);
        await factory.SeedProfileAsync(third, ProfileVisibility.Public);
        (await factory.CreateAuthenticatedClient(userId).PostAsJsonAsync("/api/social/blocks", new { userId = other })).EnsureSuccessStatusCode();
        (await factory.CreateAuthenticatedClient(third).PostAsJsonAsync("/api/social/blocks", new { userId })).EnsureSuccessStatusCode();

        await factory.PublishUserDeletedAsync(NewMessage(userId));
        await factory.WaitForTombstoneAsync(userId);

        int remaining = await factory.CountBlocksAsync(userId, other) + await factory.CountBlocksAsync(third, userId);
        remaining.Should().Be(0);
    }

    [Fact]
    public async Task Follow_AfterTheAccountWasDeleted_Returns403()
    {
        Guid userId = Guid.CreateVersion7();
        Guid target = Guid.CreateVersion7();
        await factory.SeedProfileAsync(target, ProfileVisibility.Public);
        await factory.PublishUserDeletedAsync(NewMessage(userId));
        await factory.WaitForTombstoneAsync(userId);

        using HttpResponseMessage response = await factory.CreateAuthenticatedClient(userId).PostAsJsonAsync("/api/social/follows", new { userId = target });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static UserDeleted NewMessage(Guid userId) => new()
    {
        MessageId = Guid.CreateVersion7(),
        OccurredAtUtc = DateTime.UtcNow,
        UserId = userId
    };
}
