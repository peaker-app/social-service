using System.Net;
using System.Net.Http.Json;
using Common.Contracts.Users;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using SocialService.Application.Clubs;
using SocialService.Application.Users.ExportMySocialData;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class ClubRankingEndpointsTests(SocialServiceApiFactory factory)
{
    private const string ClubsRoute = "/api/social/clubs";
    private static readonly DateTime Base = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly ThisYear = new(DateTime.UtcNow.Year, 3, 1);
    private static readonly DateOnly LastYear = ThisYear.AddYears(-1);

    [Theory]
    [InlineData("DistinctPeaks", "Year", 1, 1, 1)]
    [InlineData("DistinctPeaks", "AllTime", 2, 1, 2)]
    [InlineData("Ascents", "Year", 2, 1, 2)]
    [InlineData("Ascents", "AllTime", 3, 1, 2)]
    [InlineData("AltitudeMeters", "Year", 6808, 5000, 2)]
    [InlineData("AltitudeMeters", "AllTime", 7808, 5000, 2)]
    public async Task Ranking_ComputesEachMetricAndPeriodFromPublicAscents(
        string metric,
        string period,
        long first,
        long second,
        int secondPosition)
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync();
        Guid climber = await MemberAsync(club.Id);
        Guid other = await MemberAsync(club.Id);
        Guid aneto = Guid.CreateVersion7();
        await RegisterAsync(climber, new Ascent(aneto, 3404, ThisYear));
        await RegisterAsync(climber, new Ascent(aneto, 3404, ThisYear.AddDays(1)));
        await RegisterAsync(climber, new Ascent(Guid.CreateVersion7(), 1000, LastYear));
        await RegisterAsync(other, new Ascent(Guid.CreateVersion7(), 5000, ThisYear));
        await RegisterAsync(other, new Ascent(Guid.CreateVersion7(), 8000, ThisYear), "FollowersOnly");

        ClubRankingResponse ranking = await RankingAsync(owner, club.Id, $"metric={metric}&period={period}");

        ranking.Page.Items.Should().Equal(
            new ClubRankingEntryResponse(1, climber, first),
            new ClubRankingEntryResponse(secondPosition, other, second));
        ranking.Me.Should().Be(new MyClubRankingResponse(null, 0, true));
    }

    [Fact]
    public async Task Ranking_NamesPrivateProfilesToAnyoneButHidesWhoBlockedTheViewerAndHiddenProfiles()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync();
        Guid reserved = await MemberAsync(club.Id, ProfileVisibility.Private);
        Guid blocker = await MemberAsync(club.Id);
        Guid hidden = await MemberAsync(club.Id);
        Guid viewer = await UserAsync();
        await RegisterAsync(reserved, new Ascent(Guid.CreateVersion7(), 3000, ThisYear));
        await RegisterAsync(blocker, new Ascent(Guid.CreateVersion7(), 2000, ThisYear));
        await RegisterAsync(hidden, new Ascent(Guid.CreateVersion7(), 1000, ThisYear));
        (await PostAsync(blocker, "/api/social/blocks", new { userId = viewer })).EnsureSuccessStatusCode();
        await factory.ExecuteSqlAsync($"UPDATE profile_directory SET moderation_status = 'Hidden' WHERE user_id = '{hidden}'");

        ClubRankingResponse anonymous = await RankingAsync(null, club.Id, "metric=AltitudeMeters");
        ClubRankingResponse blocked = await RankingAsync(viewer, club.Id, "metric=AltitudeMeters");

        anonymous.Page.Items.Select(item => item.UserId).Should().Equal(reserved, blocker);
        anonymous.Me.Should().BeNull();
        blocked.Page.Items.Select(item => item.UserId).Should().Equal(reserved, null);
        (await RankingAsync(owner, club.Id, "metric=AltitudeMeters")).Page.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task RankingSwitch_TakesYouOutAndBackKeepingYourValue()
    {
        (_, ClubDetailResponse club) = await ClubAsync();
        Guid climber = await MemberAsync(club.Id);
        await RegisterAsync(climber, new Ascent(Guid.CreateVersion7(), 3404, ThisYear));
        string route = $"{ClubsRoute}/{club.Id}/members/me/ranking";

        (await PutAsync(climber, route, new { visible = false })).StatusCode.Should().Be(HttpStatusCode.NoContent);

        ClubRankingResponse hiddenView = await RankingAsync(climber, club.Id, "metric=AltitudeMeters");
        hiddenView.Page.Items.Should().BeEmpty();
        hiddenView.Me.Should().Be(new MyClubRankingResponse(null, 3404, false));
        (await ExportAsync(climber)).ClubMemberships.Should().ContainSingle().Which.ShowInRanking.Should().BeFalse();

        (await PutAsync(climber, route, new { visible = true })).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await RankingAsync(climber, club.Id, "metric=AltitudeMeters")).Me.Should().Be(new MyClubRankingResponse(1, 3404, true));
    }

    [Fact]
    public async Task RankingSwitch_ForAnOutsiderOrWithoutAValue_IsRejected()
    {
        (_, ClubDetailResponse club) = await ClubAsync();
        Guid outsider = await UserAsync();
        string route = $"{ClubsRoute}/{club.Id}/members/me/ranking";

        HttpResponseMessage notMember = await PutAsync(outsider, route, new { visible = false });
        HttpResponseMessage noValue = await PutAsync(outsider, route, new { });
        using HttpClient anonymous = factory.CreateClient();

        notMember.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await notMember.Content.ReadFromJsonAsync<ProblemDetails>())!.Title.Should().Be("Club.MemberNotFound");
        noValue.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await anonymous.PutAsJsonAsync(route, new { visible = false })).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Ranking_DropsWhoLeavesOrIsDeleted()
    {
        (_, ClubDetailResponse club) = await ClubAsync();
        Guid leaver = await MemberAsync(club.Id);
        Guid deleted = await MemberAsync(club.Id);
        await RegisterAsync(leaver, new Ascent(Guid.CreateVersion7(), 3404, ThisYear));
        await RegisterAsync(deleted, new Ascent(Guid.CreateVersion7(), 3404, ThisYear));
        (await RankingAsync(null, club.Id, "")).Page.TotalCount.Should().Be(2);

        (await DeleteAsync(leaver, $"{ClubsRoute}/{club.Id}/members/me")).EnsureSuccessStatusCode();
        await factory.PublishUserDeletedAsync(new UserDeleted { MessageId = Guid.CreateVersion7(), UserId = deleted, OccurredAtUtc = DateTime.UtcNow });
        await factory.WaitForTombstoneAsync(deleted);

        (await RankingAsync(null, club.Id, "")).Page.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Ranking_OfAPrivateClubForAnOutsiderOrOfAHiddenClub_IsNotFound()
    {
        (Guid owner, ClubDetailResponse privateClub) = await ClubAsync("Request", "Private");
        (_, ClubDetailResponse hiddenClub) = await ClubAsync();
        await factory.ExecuteSqlAsync($"UPDATE clubs SET moderation_status = 'Hidden' WHERE id = '{hiddenClub.Id}'");

        (await StatusAsync(null, $"{ClubsRoute}/{privateClub.Id}/ranking")).Should().Be(HttpStatusCode.NotFound);
        (await StatusAsync(await UserAsync(), $"{ClubsRoute}/{privateClub.Id}/ranking")).Should().Be(HttpStatusCode.NotFound);
        (await StatusAsync(owner, $"{ClubsRoute}/{privateClub.Id}/ranking")).Should().Be(HttpStatusCode.OK);
        (await StatusAsync(null, $"{ClubsRoute}/{hiddenClub.Id}/ranking")).Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("metric=Elevation", "Ranking.MetricInvalid")]
    [InlineData("period=Season", "Ranking.PeriodInvalid")]
    public async Task Ranking_WithAnUnknownMetricOrPeriod_IsABadRequest(string query, string code)
    {
        (_, ClubDetailResponse club) = await ClubAsync();
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync($"{ClubsRoute}/{club.Id}/ranking?{query}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Title.Should().Be(code);
    }

    private sealed record Ascent(Guid PeakId, int AltitudeMeters, DateOnly Date);

    private static string Token() => Guid.NewGuid().ToString("N")[..8];

    private async Task<Guid> UserAsync(ProfileVisibility visibility = ProfileVisibility.Public)
    {
        Guid user = Guid.CreateVersion7();
        await factory.SeedProfileAsync(user, visibility);

        return user;
    }

    private async Task<(Guid Owner, ClubDetailResponse Club)> ClubAsync(string joinPolicy = "Open", string visibility = "Public")
    {
        Guid owner = await UserAsync();
        HttpResponseMessage response = await PostAsync(owner, ClubsRoute, new { name = $"Club {Token()}", visibility, joinPolicy });
        response.EnsureSuccessStatusCode();

        return (owner, (await response.Content.ReadFromJsonAsync<ClubDetailResponse>())!);
    }

    private async Task<Guid> MemberAsync(Guid clubId, ProfileVisibility visibility = ProfileVisibility.Public)
    {
        Guid user = await UserAsync(visibility);
        (await PostAsync(user, $"{ClubsRoute}/{clubId}/members")).EnsureSuccessStatusCode();

        return user;
    }

    private async Task RegisterAsync(Guid userId, Ascent ascent, string visibility = "Public")
    {
        Guid ascentId = Guid.CreateVersion7();
        await factory.PublishAsync(FeedEvents.Registered(ascentId, userId, visibility, Base, peakId: ascent.PeakId) with
        {
            PeakAltitudeM = ascent.AltitudeMeters,
            AscentDate = ascent.Date
        });
        await factory.WaitForFeedAscentAsync(ascentId, stored => stored.RegisteredAtUtc is not null);
    }

    private async Task<HttpResponseMessage> PostAsync(Guid user, string path, object? body = null)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        return body is null ? await client.PostAsync(path, null) : await client.PostAsJsonAsync(path, body);
    }

    private async Task<HttpResponseMessage> PutAsync(Guid user, string path, object body)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        return await client.PutAsJsonAsync(path, body);
    }

    private async Task<HttpResponseMessage> DeleteAsync(Guid user, string path)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        return await client.DeleteAsync(path);
    }

    private HttpClient ClientFor(Guid? user) => user is Guid id ? factory.CreateAuthenticatedClient(id) : factory.CreateClient();

    private async Task<HttpStatusCode> StatusAsync(Guid? user, string path)
    {
        using HttpClient client = ClientFor(user);

        return (await client.GetAsync(path)).StatusCode;
    }

    private async Task<ClubRankingResponse> RankingAsync(Guid? user, Guid clubId, string query)
    {
        using HttpClient client = ClientFor(user);

        return (await client.GetFromJsonAsync<ClubRankingResponse>($"{ClubsRoute}/{clubId}/ranking?{query}"))!;
    }

    private async Task<SocialExportResponse> ExportAsync(Guid user)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        return (await client.GetFromJsonAsync<SocialExportResponse>("/api/social/me/export"))!;
    }
}
