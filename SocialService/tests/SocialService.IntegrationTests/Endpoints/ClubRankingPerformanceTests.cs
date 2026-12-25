using System.Diagnostics;
using System.Net.Http.Json;
using FluentAssertions;
using SocialService.Application.Clubs;
using SocialService.Domain.Profiles;
using Xunit;
using Xunit.Abstractions;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class ClubRankingPerformanceTests(SocialServiceApiFactory factory, ITestOutputHelper output)
{
    private const int Members = 500;
    private const int AscentsPerMember = 40;
    private const int Runs = 20;

    [Theory]
    [InlineData("DistinctPeaks", "Year")]
    [InlineData("Ascents", "AllTime")]
    [InlineData("AltitudeMeters", "Year")]
    [InlineData("AltitudeMeters", "AllTime")]
    public async Task Ranking_OfFiveHundredMembers_StaysUnderTheBudget(string metric, string period)
    {
        Guid owner = Guid.CreateVersion7();
        await factory.SeedProfileAsync(owner, ProfileVisibility.Public);
        ClubDetailResponse club = await CreateClubAsync(owner);
        await SeedAsync(club.Id, owner.ToString("N"));
        using HttpClient client = factory.CreateAuthenticatedClient(owner);
        string path = $"/api/social/clubs/{club.Id}/ranking?metric={metric}&period={period}&page=1&size=20";

        ClubRankingResponse ranking = (await client.GetFromJsonAsync<ClubRankingResponse>(path))!;
        double median = await MedianMillisecondsAsync(client, path);

        output.WriteLine($"Ranking {metric} {period}: mediana {median:F1} ms en {Runs} ejecuciones");
        ranking.Page.TotalCount.Should().Be(Members);
        ranking.Page.Items.Should().HaveCount(20);
        median.Should().BeLessThan(300);
    }

    private async Task<ClubDetailResponse> CreateClubAsync(Guid owner)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(owner);
        HttpResponseMessage response = await client.PostAsJsonAsync("/api/social/clubs", new
        {
            name = $"Ranking {Guid.NewGuid().ToString("N")[..8]}",
            visibility = "Public",
            joinPolicy = "Open"
        });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<ClubDetailResponse>())!;
    }

    private async Task SeedAsync(Guid clubId, string seed)
    {
        DateOnly thisYear = new(DateTime.UtcNow.Year, 1, 1);

        await factory.ExecuteSqlAsync($"""
            INSERT INTO club_memberships (id, club_id, user_id, role, status, joined_at_utc, created_at_utc, updated_at_utc)
            SELECT gen_random_uuid(), '{clubId}', md5('{seed}' || g)::uuid, 'Member', 'Active', now(), now(), now()
            FROM generate_series(1, {Members}) AS g;

            INSERT INTO feed_ascents (ascent_id, user_id, peak_id, peak_name, peak_altitude_m, ascent_date, visibility,
                moderation_status, registered_at_utc, is_deleted, last_event_at_utc, created_at_utc, updated_at_utc)
            SELECT gen_random_uuid(), md5('{seed}' || (g % {Members} + 1))::uuid, md5('peak' || (g % 7000))::uuid, 'Pico',
                1000 + (g % 3000),
                DATE '{thisYear:yyyy-MM-dd}' + ((g / {Members}) % 20) * 15 - CASE WHEN g / {Members} >= 20 THEN 400 ELSE 0 END,
                CASE WHEN (g / {Members}) % 5 = 2 THEN 'FollowersOnly' ELSE 'Public' END,
                'Visible', now(), false, now(), now(), now()
            FROM generate_series(1, {Members * AscentsPerMember}) AS g;

            ANALYZE club_memberships; ANALYZE feed_ascents;
            """);
    }

    private static async Task<double> MedianMillisecondsAsync(HttpClient client, string path)
    {
        List<double> timings = [];

        for (int run = 0; run < Runs; run++)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            (await client.GetAsync(path)).EnsureSuccessStatusCode();
            timings.Add(stopwatch.Elapsed.TotalMilliseconds);
        }

        timings.Sort();

        return timings[Runs / 2];
    }
}
