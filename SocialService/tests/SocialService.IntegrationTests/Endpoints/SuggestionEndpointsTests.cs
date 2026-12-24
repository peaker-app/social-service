using System.Net;
using System.Net.Http.Json;
using Common.Contracts.Users;
using FluentAssertions;
using SocialService.Application.Suggestions;
using SocialService.Application.Users.ExportMySocialData;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class SuggestionEndpointsTests(SocialServiceApiFactory factory)
{
    private const string Route = "/api/social/suggestions";
    private const string SettingsRoute = "/api/social/me/suggestion-settings";
    private static readonly DateTime Base = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Suggestions_ScorePeaksInCommonAndZone()
    {
        Guid viewer = await UserAsync(country: "IS");
        Guid[] peaks = Peaks(3);
        await ClimbAsync(viewer, "Private", peaks);
        Guid twoPeaks = await UserAsync(country: "NO");
        await ClimbAsync(twoPeaks, "Public", peaks[0], peaks[1]);
        Guid onePeakSameZone = await UserAsync(country: "IS");
        await ClimbAsync(onePeakSameZone, "Public", peaks[2]);
        Guid zoneOnly = await UserAsync(country: "IS");
        Guid nothing = await UserAsync(country: "NO");

        IReadOnlyList<SuggestionResponse> suggestions = await SuggestionsAsync(viewer, 20);

        suggestions.Should().ContainInOrder(
            new SuggestionResponse(twoPeaks, 2, false),
            new SuggestionResponse(onePeakSameZone, 1, true),
            new SuggestionResponse(zoneOnly, 0, true));
        suggestions.Select(item => item.UserId).Should().NotContain([nothing, viewer]);
    }

    [Fact]
    public async Task Suggestions_CapTheScoreAtTenPeaksButReportTheRealCount()
    {
        Guid viewer = await UserAsync(country: "AD");
        Guid[] peaks = Peaks(12);
        await ClimbAsync(viewer, "Public", peaks);
        Guid twelve = await UserAsync(country: "FR");
        await ClimbAsync(twelve, "Public", peaks);
        Guid tenAndZone = await UserAsync(country: "AD");
        await ClimbAsync(tenAndZone, "Public", peaks[..10]);

        IReadOnlyList<SuggestionResponse> suggestions = await SuggestionsAsync(viewer, 2);

        suggestions.Should().Equal(new SuggestionResponse(tenAndZone, 10, true), new SuggestionResponse(twelve, 12, false));
    }

    [Fact]
    public async Task Suggestions_OnlyCountTheCandidatesPublicAscents()
    {
        Guid viewer = await UserAsync(country: "SM");
        Guid peak = Guid.CreateVersion7();
        await ClimbAsync(viewer, "Public", peak);
        Guid hiding = await UserAsync(country: "FR");
        await ClimbAsync(hiding, "FollowersOnly", peak);
        await ClimbAsync(hiding, "Private", peak);

        (await SuggestionsAsync(viewer, 20)).Select(item => item.UserId).Should().NotContain(hiding);
    }

    [Fact]
    public async Task Suggestions_APrivateProfileComesWithoutReason()
    {
        Guid viewer = await UserAsync(country: "MC");
        Guid peak = Guid.CreateVersion7();
        await ClimbAsync(viewer, "Public", peak);
        Guid closed = await UserAsync(ProfileVisibility.Private, "MC");
        await ClimbAsync(closed, "Public", peak);

        (await SuggestionsAsync(viewer, 20)).Should().ContainSingle().Which.Should().Be(new SuggestionResponse(closed, null, null));
    }

    [Fact]
    public async Task Suggestions_LeaveOutEveryExcludedPersonEvenWhenTheScoreIsCached()
    {
        Guid viewer = await UserAsync(country: "LU");
        Guid peak = Guid.CreateVersion7();
        await ClimbAsync(viewer, "Public", peak);
        Guid followed = await CandidateAsync(peak);
        Guid requested = await CandidateAsync(peak, ProfileVisibility.Private);
        Guid blocked = await CandidateAsync(peak);
        Guid blocker = await CandidateAsync(peak);
        Guid hidden = await CandidateAsync(peak);
        Guid optedOut = await CandidateAsync(peak);
        Guid dismissed = await CandidateAsync(peak);
        Guid kept = await CandidateAsync(peak);
        (await SuggestionsAsync(viewer, 20)).Should().HaveCount(8);

        await PostAsync(viewer, "/api/social/follows", new { userId = followed });
        await PostAsync(viewer, "/api/social/follows", new { userId = requested });
        await PostAsync(viewer, "/api/social/blocks", new { userId = blocked });
        await PostAsync(blocker, "/api/social/blocks", new { userId = viewer });
        await factory.ExecuteSqlAsync($"UPDATE profile_directory SET moderation_status = 'Hidden' WHERE user_id = '{hidden}'");
        (await PutSettingsAsync(optedOut, new { suggestMe = false })).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await PostAsync(viewer, $"{Route}/{dismissed}/dismiss")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await SuggestionsAsync(viewer, 20)).Select(item => item.UserId).Should().Equal(kept);
    }

    [Fact]
    public async Task Suggestions_ExclusionsAlsoApplyBeforeTheFirstScore()
    {
        Guid viewer = await UserAsync(country: "MT");
        Guid peak = Guid.CreateVersion7();
        await ClimbAsync(viewer, "Public", peak);
        Guid followed = await CandidateAsync(peak);
        Guid optedOut = await CandidateAsync(peak);
        Guid kept = await CandidateAsync(peak);
        await PostAsync(viewer, "/api/social/follows", new { userId = followed });
        await PutSettingsAsync(optedOut, new { suggestMe = false });

        (await SuggestionsAsync(viewer, 20)).Select(item => item.UserId).Should().Equal(kept);
    }

    [Fact]
    public async Task Dismiss_IsIdempotentAndRefusesOneself()
    {
        Guid viewer = await UserAsync();
        Guid other = await UserAsync();

        (await PostAsync(viewer, $"{Route}/{other}/dismiss")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await PostAsync(viewer, $"{Route}/{other}/dismiss")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await PostAsync(viewer, $"{Route}/{viewer}/dismiss")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Settings_DefaultToSuggestMeAndCanBeTurnedOffAndOn()
    {
        Guid user = await UserAsync();

        (await SettingsAsync(user)).SuggestMe.Should().BeTrue();
        (await PutSettingsAsync(user, new { suggestMe = false })).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await SettingsAsync(user)).SuggestMe.Should().BeFalse();
        (await PutSettingsAsync(user, new { suggestMe = true })).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await SettingsAsync(user)).SuggestMe.Should().BeTrue();
        (await PutSettingsAsync(user, new { })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Export_CarriesTheDismissalsAndTheSetting()
    {
        Guid user = await UserAsync();
        Guid other = await UserAsync();
        await PostAsync(user, $"{Route}/{other}/dismiss");
        await PutSettingsAsync(user, new { suggestMe = false });
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        SocialExportResponse export = (await client.GetFromJsonAsync<SocialExportResponse>("/api/social/me/export"))!;

        export.DismissedSuggestions.Should().ContainSingle().Which.UserId.Should().Be(other);
        export.SuggestMe.Should().BeFalse();
    }

    [Fact]
    public async Task UserDeleted_ForgetsTheDismissalsInBothDirectionsAndTheOptOut()
    {
        Guid user = await UserAsync();
        Guid other = await UserAsync();
        await PostAsync(user, $"{Route}/{other}/dismiss");
        await PostAsync(other, $"{Route}/{user}/dismiss");
        await PutSettingsAsync(user, new { suggestMe = false });

        await factory.PublishUserDeletedAsync(new UserDeleted { MessageId = Guid.CreateVersion7(), UserId = user, OccurredAtUtc = DateTime.UtcNow });
        await factory.WaitForTombstoneAsync(user);

        (await SuggestionRowsAsync(user)).Should().Be(0);
        (await SettingsAsync(other)).SuggestMe.Should().BeTrue();
    }

    [Fact]
    public async Task Suggestions_WithoutAToken_Return401()
    {
        using HttpClient client = factory.CreateClient();

        (await client.GetAsync(Route)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await client.PostAsync($"{Route}/{Guid.CreateVersion7()}/dismiss", null)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await client.GetAsync(SettingsRoute)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public async Task Suggestions_WithASizeOutOfRange_Return400(int size)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(await UserAsync());

        (await client.GetAsync($"{Route}?size={size}")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static Guid[] Peaks(int count) => Enumerable.Range(0, count).Select(_ => Guid.CreateVersion7()).ToArray();

    private async Task<Guid> UserAsync(ProfileVisibility visibility = ProfileVisibility.Public, string? country = null)
    {
        Guid user = Guid.CreateVersion7();
        await factory.SeedProfileAsync(user, visibility);

        if (country is not null)
        {
            await factory.ExecuteSqlAsync($"UPDATE profile_directory SET country_code = '{country}' WHERE user_id = '{user}'");
        }

        return user;
    }

    private async Task<Guid> CandidateAsync(Guid peak, ProfileVisibility visibility = ProfileVisibility.Public)
    {
        Guid candidate = await UserAsync(visibility, "FR");
        await ClimbAsync(candidate, "Public", peak);

        return candidate;
    }

    private async Task ClimbAsync(Guid userId, string visibility, params Guid[] peaks)
    {
        foreach (Guid peak in peaks)
        {
            Guid ascentId = Guid.CreateVersion7();
            await factory.PublishAsync(FeedEvents.Registered(ascentId, userId, visibility, Base, peakId: peak));
            await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.RegisteredAtUtc is not null);
        }
    }

    private async Task<IReadOnlyList<SuggestionResponse>> SuggestionsAsync(Guid viewer, int size)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(viewer);

        return (await client.GetFromJsonAsync<List<SuggestionResponse>>($"{Route}?size={size}"))!;
    }

    private async Task<SuggestionSettingsResponse> SettingsAsync(Guid user)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        return (await client.GetFromJsonAsync<SuggestionSettingsResponse>(SettingsRoute))!;
    }

    private async Task<HttpResponseMessage> PutSettingsAsync(Guid user, object body)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        return await client.PutAsJsonAsync(SettingsRoute, body);
    }

    private async Task<HttpResponseMessage> PostAsync(Guid user, string path, object? body = null)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        return body is null ? await client.PostAsync(path, null) : await client.PostAsJsonAsync(path, body);
    }

    private Task<int> SuggestionRowsAsync(Guid user) => factory.CountSuggestionRowsAsync(user);
}
