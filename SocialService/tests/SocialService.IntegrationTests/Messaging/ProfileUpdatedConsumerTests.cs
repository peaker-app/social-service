using System.Net;
using System.Net.Http.Json;
using Common.Contracts.Profiles;
using Common.Contracts.Users;
using FluentAssertions;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.IntegrationTests.Messaging;

[Collection(nameof(SocialServiceCollection))]
public sealed class ProfileUpdatedConsumerTests(SocialServiceApiFactory factory)
{
    [Fact]
    public async Task Consume_ForANewProfile_ProjectsItsVisibility()
    {
        Guid userId = Guid.CreateVersion7();

        await factory.PublishAsync(NewMessage(userId, "Private", DateTime.UtcNow));

        (await factory.WaitForProfileVisibilityAsync(userId, ProfileVisibility.Private)).Should().BeTrue();
    }

    [Fact]
    public async Task Consume_AnEventWhoseTimestampHasNoKind_IsStillProjected()
    {
        Guid userId = Guid.CreateVersion7();
        DateTime readBackFromMySql = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

        await factory.PublishAsync(NewMessage(userId, "Public", readBackFromMySql));

        (await factory.WaitForProfileVisibilityAsync(userId, ProfileVisibility.Public)).Should().BeTrue();
    }

    [Fact]
    public async Task Consume_WhenTheProfileBecomesPublic_AcceptsThePendingRequests()
    {
        Guid owner = Guid.CreateVersion7();
        Guid requester = Guid.CreateVersion7();
        await factory.SeedProfileAsync(owner, ProfileVisibility.Private);
        using HttpClient requesterClient = factory.CreateAuthenticatedClient(requester);
        (await requesterClient.PostAsJsonAsync("/api/social/follows", new { userId = owner })).EnsureSuccessStatusCode();

        await factory.PublishAsync(NewMessage(owner, "Public", DateTime.UtcNow));
        await factory.WaitForProfileVisibilityAsync(owner, ProfileVisibility.Public);

        (await factory.ReadFollowStatusAsync(requester, owner)).Should().Be(FollowStatus.Accepted);
        (await factory.WaitForPublishedFollowAcceptedAsync(requester, owner)).Should().BeTrue();
    }

    [Fact]
    public async Task Consume_AnOlderEventAfterANewerOne_KeepsTheNewerVisibility()
    {
        Guid userId = Guid.CreateVersion7();
        DateTime now = DateTime.UtcNow;
        await factory.PublishAsync(NewMessage(userId, "Private", now));
        await factory.WaitForProfileVisibilityAsync(userId, ProfileVisibility.Private);

        await factory.PublishAsync(NewMessage(userId, "Public", now.AddMinutes(-10)));
        await Task.Delay(TimeSpan.FromSeconds(2));

        (await factory.ReadProfileVisibilityAsync(userId)).Should().Be(ProfileVisibility.Private);
    }

    [Fact]
    public async Task Consume_AfterTheUserWasDeleted_DoesNotProjectTheProfileAgain()
    {
        Guid userId = Guid.CreateVersion7();
        await factory.PublishUserDeletedAsync(new UserDeleted
        {
            MessageId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            UserId = userId
        });
        await factory.WaitForTombstoneAsync(userId);

        await factory.PublishAsync(NewMessage(userId, "Public", DateTime.UtcNow));
        await Task.Delay(TimeSpan.FromSeconds(2));

        (await factory.ReadProfileVisibilityAsync(userId)).Should().BeNull();
    }

    [Fact]
    public async Task Consume_ProjectsTheCountryAndALaterEventWithoutItClearsIt()
    {
        Guid userId = Guid.CreateVersion7();
        DateTime now = DateTime.UtcNow;

        await factory.PublishAsync(NewMessage(userId, "Public", now) with { CountryCode = "ES" });
        (await WaitForCountryAsync(userId, "ES")).Should().BeTrue();

        await factory.PublishAsync(NewMessage(userId, "Public", now.AddSeconds(1)));
        (await WaitForCountryAsync(userId, null)).Should().BeTrue();
    }

    private async Task<bool> WaitForCountryAsync(Guid userId, string? expected)
    {
        for (int attempt = 0; attempt < 40; attempt++)
        {
            SocialProfile? profile = await factory.ReadProfileAsync(userId);

            if (profile is not null && profile.CountryCode == expected)
            {
                return true;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500));
        }

        return false;
    }

    private static ProfileUpdated NewMessage(Guid userId, string visibility, DateTime occurredAtUtc) => new()
    {
        MessageId = Guid.CreateVersion7(),
        OccurredAtUtc = occurredAtUtc,
        ProfileId = Guid.CreateVersion7(),
        UserId = userId,
        DisplayName = "Rubén",
        Slug = $"ruben-{userId:N}"[..20],
        Visibility = visibility
    };
}
