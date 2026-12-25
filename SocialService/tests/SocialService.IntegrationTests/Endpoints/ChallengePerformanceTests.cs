using System.Diagnostics;
using System.Net.Http.Json;
using Common.Application.Pagination;
using FluentAssertions;
using SocialService.Application.Challenges;
using SocialService.Application.Clubs;
using SocialService.Domain.Challenges;
using SocialService.Domain.Profiles;
using Xunit;
using Xunit.Abstractions;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class ChallengePerformanceTests(SocialServiceApiFactory factory, ITestOutputHelper output)
{
    private const int Members = 500;
    private const int AscentsPerMember = 20;
    private const int Runs = 20;

    [Fact]
    public async Task ClubChallengeMembers_WithFiveHundredParticipants_StaysWellUnderTheBudget()
    {
        Guid owner = Guid.CreateVersion7();
        await factory.SeedProfileAsync(owner, ProfileVisibility.Public);
        ClubDetailResponse club = await CreateClubAsync(owner);
        Guid challenge = await factory.SeedChallengeAsync(new ChallengeGoal(ChallengeKind.NewPeaks, 50, null));
        await SeedAsync(club.Id, challenge, owner.ToString("N"));
        using HttpClient client = factory.CreateAuthenticatedClient(owner);
        string path = $"/api/social/clubs/{club.Id}/challenges/{challenge}/members?page=1&size=20";

        PagedResult<ClubChallengeMemberResponse> page = (await client.GetFromJsonAsync<PagedResult<ClubChallengeMemberResponse>>(path))!;
        double median = await MedianMillisecondsAsync(client, path);

        output.WriteLine($"Miembros apuntados: mediana {median:F1} ms en {Runs} ejecuciones");
        page.TotalCount.Should().Be(Members);
        page.Items.Should().HaveCount(20).And.OnlyContain(item => item.Progress > 0);
        median.Should().BeLessThan(500);
    }

    private async Task<ClubDetailResponse> CreateClubAsync(Guid owner)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(owner);
        HttpResponseMessage response = await client.PostAsJsonAsync("/api/social/clubs", new
        {
            name = $"Medida {Guid.NewGuid().ToString("N")[..8]}",
            visibility = "Public",
            joinPolicy = "Open"
        });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<ClubDetailResponse>())!;
    }

    private async Task SeedAsync(Guid clubId, Guid challengeId, string seed)
    {
        DateOnly monthStart = new(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);

        await factory.ExecuteSqlAsync($"""
            INSERT INTO club_memberships (id, club_id, user_id, role, status, joined_at_utc, created_at_utc, updated_at_utc)
            SELECT gen_random_uuid(), '{clubId}', md5('{seed}' || g)::uuid, 'Member', 'Active', now(), now(), now()
            FROM generate_series(1, {Members}) AS g;

            INSERT INTO challenge_participants (id, challenge_id, user_id, joined_on, joined_at_utc, created_at_utc, updated_at_utc)
            SELECT gen_random_uuid(), '{challengeId}', md5('{seed}' || g)::uuid, DATE '{monthStart:yyyy-MM-dd}', now(), now(), now()
            FROM generate_series(1, {Members}) AS g;

            INSERT INTO feed_ascents (ascent_id, user_id, peak_id, peak_name, peak_altitude_m, ascent_date, visibility,
                moderation_status, registered_at_utc, is_deleted, last_event_at_utc, created_at_utc, updated_at_utc)
            SELECT gen_random_uuid(), md5('{seed}' || (g % {Members} + 1))::uuid, md5('peak' || (g % 7000))::uuid, 'Pico', 3000,
                CASE WHEN (g / {Members}) % 4 = 1 THEN DATE '{monthStart.AddMonths(-3):yyyy-MM-dd}' ELSE DATE '{monthStart:yyyy-MM-dd}' END,
                CASE WHEN (g / {Members}) % 5 = 2 THEN 'Private' ELSE 'Public' END,
                'Visible', now(), false, now(), now(), now()
            FROM generate_series(1, {Members * AscentsPerMember}) AS g;

            ANALYZE club_memberships; ANALYZE challenge_participants; ANALYZE feed_ascents;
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
