using System.Diagnostics;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using SocialService.Application.Suggestions;
using SocialService.Infrastructure.Suggestions;
using Xunit;
using Xunit.Abstractions;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class SuggestionPerformanceTests(SocialServiceApiFactory factory, ITestOutputHelper output)
{
    private const int Ascents = 1_000_000;
    private const int Climbers = 50_000;
    private const int Compatriots = 20_000;
    private const int Peaks = 20_000;
    private const int HotPeaks = 10;
    private const int HotPeakAscents = 50_000;
    private const int ViewerPeaks = 200;
    private const int Runs = 10;

    [Fact]
    public async Task Suggestions_WithAMillionAscentsAndHotPeaks_StayUnderTheBudget()
    {
        Guid viewer = Guid.CreateVersion7();
        string seed = viewer.ToString("N");
        await SeedAsync(viewer, seed);

        IReadOnlyList<ScoredCandidate> scored = await ScoreAsync(viewer);
        double median = await MedianMillisecondsAsync(viewer);
        IReadOnlyList<string> plan = await factory.ExplainSuggestionsAsync(viewer);

        output.WriteLine($"Puntuación sin caché: mediana {median:F1} ms en {Runs} ejecuciones");
        output.WriteLine(string.Join(Environment.NewLine, plan));

        scored.Should().HaveCount(100);
        scored[0].PeaksInCommon.Should().BeGreaterThan(0);
        median.Should().BeLessThan(200);
    }

    private async Task SeedAsync(Guid viewer, string seed)
    {
        await factory.ExecuteSqlAsync($"""
            INSERT INTO profile_directory (user_id, visibility, moderation_status, country_code, last_event_at_utc, created_at_utc, updated_at_utc)
            SELECT md5('{seed}u' || g)::uuid, CASE WHEN g % 5 = 0 THEN 'Private' ELSE 'Public' END, 'Visible',
                CASE WHEN g < {Compatriots} THEN 'ES' ELSE 'FR' END, now(), now(), now()
            FROM generate_series(0, {Climbers - 1}) AS g
            UNION ALL
            SELECT '{viewer}'::uuid, 'Public', 'Visible', 'ES', now(), now(), now()
            """);

        await factory.ExecuteSqlAsync($"""
            INSERT INTO feed_ascents (ascent_id, user_id, peak_id, peak_name, peak_altitude_m, ascent_date, visibility,
                moderation_status, registered_at_utc, is_deleted, last_event_at_utc, created_at_utc, updated_at_utc)
            SELECT gen_random_uuid(), md5('{seed}u' || ((g::bigint * 7919) % {Climbers}))::uuid,
                md5('{seed}p' || CASE WHEN g <= {HotPeaks * HotPeakAscents} THEN g % {HotPeaks} ELSE g % {Peaks} END)::uuid,
                'Pico', 3000, DATE '2020-01-01' + (g % 2000),
                CASE WHEN g % 10 < 7 THEN 'Public' WHEN g % 10 < 9 THEN 'FollowersOnly' ELSE 'Private' END,
                'Visible', now(), false, now(), now(), now()
            FROM generate_series(1, {Ascents}) AS g
            """);

        await factory.ExecuteSqlAsync($"""
            INSERT INTO feed_ascents (ascent_id, user_id, peak_id, peak_name, peak_altitude_m, ascent_date, visibility,
                moderation_status, registered_at_utc, is_deleted, last_event_at_utc, created_at_utc, updated_at_utc)
            SELECT gen_random_uuid(), '{viewer}'::uuid, md5('{seed}p' || g)::uuid, 'Pico', 3000, DATE '2026-07-01' - g,
                'Private', 'Visible', now(), false, now(), now(), now()
            FROM generate_series(0, {ViewerPeaks - 1}) AS g
            """);

        await factory.ExecuteSqlAsync("ANALYZE feed_ascents; ANALYZE profile_directory;");
    }

    private async Task<IReadOnlyList<ScoredCandidate>> ScoreAsync(Guid viewer)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        SuggestionScorer scorer = scope.ServiceProvider.GetRequiredService<SuggestionScorer>();

        return await scorer.ScoreAsync(viewer, CancellationToken.None);
    }

    private async Task<double> MedianMillisecondsAsync(Guid viewer)
    {
        List<double> timings = [];

        for (int run = 0; run < Runs; run++)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            await ScoreAsync(viewer);
            timings.Add(stopwatch.Elapsed.TotalMilliseconds);
        }

        timings.Sort();

        return timings[Runs / 2];
    }
}
