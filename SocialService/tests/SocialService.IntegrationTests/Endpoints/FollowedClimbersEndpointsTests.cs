using System.Net;
using System.Net.Http.Json;
using Common.Application.Pagination;
using FluentAssertions;
using SocialService.Application.Peaks;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class FollowedClimbersEndpointsTests(SocialServiceApiFactory factory)
{
    private static readonly DateTime Base = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task FollowedClimbers_CountWhatTheRequesterWouldSeeOnEachAscent()
    {
        Guid viewer = await UserAsync();
        Guid peak = Guid.CreateVersion7();
        Guid open = await UserAsync();
        Guid closed = await UserAsync(ProfileVisibility.Private);
        Guid pending = await UserAsync(ProfileVisibility.Private);
        Guid stranger = await UserAsync();
        Guid onlyPrivate = await UserAsync();
        await FollowAsync(viewer, open);
        await FollowAcceptedAsync(viewer, closed);
        await FollowAsync(viewer, pending);
        await FollowAsync(viewer, onlyPrivate);
        await RegisterAsync(open, "Public", peak);
        await RegisterAsync(open, "FollowersOnly", peak);
        await RegisterAsync(open, "Private", peak);
        await RegisterAsync(closed, "Public", peak);
        await RegisterAsync(closed, "FollowersOnly", peak);
        await RegisterAsync(pending, "Public", peak);
        await RegisterAsync(stranger, "Public", peak);
        await RegisterAsync(onlyPrivate, "Private", peak);
        await RegisterAsync(viewer, "Public", peak);

        PagedResult<FollowedClimberResponse> climbers = await ClimbersAsync(viewer, peak);

        climbers.TotalCount.Should().Be(2);
        climbers.Items.Should().BeEquivalentTo(
        [
            new FollowedClimberResponse(open, 2, new DateOnly(2026, 7, 1)),
            new FollowedClimberResponse(closed, 2, new DateOnly(2026, 7, 1))
        ]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FollowedClimbers_LeaveOutABlockInEitherDirection(bool climberBlocksViewer)
    {
        Guid viewer = await UserAsync();
        Guid climber = await UserAsync();
        Guid peak = Guid.CreateVersion7();
        await FollowAsync(viewer, climber);
        await RegisterAsync(climber, "Public", peak);
        (await ClimbersAsync(viewer, peak)).Items.Should().ContainSingle();

        (await (climberBlocksViewer ? BlockAsync(climber, viewer) : BlockAsync(viewer, climber))).EnsureSuccessStatusCode();

        (await ClimbersAsync(viewer, peak)).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task FollowedClimbers_LeaveOutProfilesHiddenByModeration()
    {
        Guid viewer = await UserAsync();
        Guid climber = await UserAsync();
        Guid peak = Guid.CreateVersion7();
        await FollowAsync(viewer, climber);
        await RegisterAsync(climber, "Public", peak);

        await factory.ExecuteSqlAsync($"UPDATE profile_directory SET moderation_status = 'Hidden' WHERE user_id = '{climber}'");

        (await ClimbersAsync(viewer, peak)).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task FollowedClimbers_LeaveOutHiddenDeletedAndOtherPeaksAscents()
    {
        Guid viewer = await UserAsync();
        Guid climber = await UserAsync();
        Guid peak = Guid.CreateVersion7();
        await FollowAsync(viewer, climber);
        Guid hidden = await RegisterAsync(climber, "Public", peak);
        Guid deleted = await RegisterAsync(climber, "Public", peak);
        await RegisterAsync(climber, "Public", Guid.CreateVersion7());
        await factory.ExecuteSqlAsync($"UPDATE feed_ascents SET moderation_status = 'Hidden' WHERE ascent_id = '{hidden}'");
        await factory.PublishAsync(FeedEvents.Deleted(deleted, climber, Base.AddMinutes(5)));
        await factory.WaitForFeedAscentAsync(deleted, ascent => ascent.IsDeleted);

        (await ClimbersAsync(viewer, peak)).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task FollowedClimbers_AreOrderedByLastAscentThenCountAndPaged()
    {
        Guid viewer = await UserAsync();
        Guid peak = Guid.CreateVersion7();
        Guid recent = await ClimberAsync(viewer, peak, new DateOnly(2026, 9, 1));
        Guid frequent = await ClimberAsync(viewer, peak, new DateOnly(2026, 8, 1), new DateOnly(2026, 6, 1));
        Guid once = await ClimberAsync(viewer, peak, new DateOnly(2026, 8, 1));

        PagedResult<FollowedClimberResponse> first = await ClimbersAsync(viewer, peak, "page=1&size=2");
        PagedResult<FollowedClimberResponse> second = await ClimbersAsync(viewer, peak, "page=2&size=2");

        first.Items.Select(item => item.UserId).Should().Equal(recent, frequent);
        first.Items[1].Should().Be(new FollowedClimberResponse(frequent, 2, new DateOnly(2026, 8, 1)));
        second.Items.Select(item => item.UserId).Should().Equal(once);
        first.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task FollowedClimbers_OfAPeakNobodyClimbed_IsEmpty()
    {
        Guid viewer = await UserAsync();

        PagedResult<FollowedClimberResponse> climbers = await ClimbersAsync(viewer, Guid.CreateVersion7());

        climbers.Items.Should().BeEmpty();
        climbers.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task FollowedClimbers_WithoutAToken_Returns401()
    {
        using HttpClient client = factory.CreateClient();

        (await client.GetAsync(Route(Guid.CreateVersion7()))).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task FollowedClimbers_WithAnInvalidPage_Returns400()
    {
        using HttpClient client = factory.CreateAuthenticatedClient(await UserAsync());

        (await client.GetAsync($"{Route(Guid.CreateVersion7())}?size=0")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static string Route(Guid peakId) => $"/api/social/peaks/{peakId}/followed-climbers";

    private async Task<Guid> UserAsync(ProfileVisibility visibility = ProfileVisibility.Public)
    {
        Guid user = Guid.CreateVersion7();
        await factory.SeedProfileAsync(user, visibility);

        return user;
    }

    private async Task<Guid> ClimberAsync(Guid viewer, Guid peak, params DateOnly[] dates)
    {
        Guid climber = await UserAsync();
        await FollowAsync(viewer, climber);

        foreach (DateOnly date in dates)
        {
            Guid ascent = await RegisterAsync(climber, "Public", peak);
            await factory.ExecuteSqlAsync($"UPDATE feed_ascents SET ascent_date = '{date:yyyy-MM-dd}' WHERE ascent_id = '{ascent}'");
        }

        return climber;
    }

    private async Task<Guid> RegisterAsync(Guid userId, string visibility, Guid peakId)
    {
        Guid ascentId = Guid.CreateVersion7();
        await factory.PublishAsync(FeedEvents.Registered(ascentId, userId, visibility, Base, peakId: peakId));
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.RegisteredAtUtc is not null);

        return ascentId;
    }

    private async Task FollowAsync(Guid follower, Guid followee) =>
        (await PostAsync(follower, "/api/social/follows", new { userId = followee })).EnsureSuccessStatusCode();

    private async Task FollowAcceptedAsync(Guid follower, Guid followee)
    {
        await FollowAsync(follower, followee);
        (await PostAsync(followee, $"/api/social/follow-requests/{follower}/accept")).EnsureSuccessStatusCode();
    }

    private async Task<HttpResponseMessage> BlockAsync(Guid blocker, Guid blocked) =>
        await PostAsync(blocker, "/api/social/blocks", new { userId = blocked });

    private async Task<HttpResponseMessage> PostAsync(Guid user, string path, object? body = null)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        return body is null ? await client.PostAsync(path, null) : await client.PostAsJsonAsync(path, body);
    }

    private async Task<PagedResult<FollowedClimberResponse>> ClimbersAsync(Guid viewer, Guid peakId, string query = "")
    {
        using HttpClient client = factory.CreateAuthenticatedClient(viewer);

        return (await client.GetFromJsonAsync<PagedResult<FollowedClimberResponse>>(
            query.Length == 0 ? Route(peakId) : $"{Route(peakId)}?{query}"))!;
    }
}
