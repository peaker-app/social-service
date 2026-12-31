using System.Diagnostics;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using SocialService.Application.Abstractions;
using SocialService.Application.Feed.GetFeed;
using Xunit;
using Xunit.Abstractions;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class FeedPerformanceTests(SocialServiceApiFactory factory, ITestOutputHelper output)
{
    private const int Ascents = 50_000;
    private const int Authors = 2_000;
    private const int Followed = 500;
    private const int Runs = 20;
    private const int PageSize = 21;
    private const int TaggedEvery = 10;
    private const int OwnAscents = 1_000;

    [Fact]
    public async Task Feed_WithFiftyThousandAscentsFiveHundredFollowedTagsAndMyOwn_StaysWellUnderTheBudget()
    {
        Guid viewer = Guid.CreateVersion7();
        string seed = viewer.ToString("N");
        await SeedAsync(viewer, seed);

        IReadOnlyList<FeedItemResponse> firstPage = await ReadAsync(viewer, null);
        double firstMedian = await MedianMillisecondsAsync(viewer, null);
        FeedCursor middle = new(firstPage[^1].RegisteredAtUtc.AddDays(-10), firstPage[^1].AscentId);
        double cursorMedian = await MedianMillisecondsAsync(viewer, middle);
        IReadOnlyList<string> plan = await factory.ExplainFeedAsync(viewer, PageSize);

        output.WriteLine($"Primera página: mediana {firstMedian:F1} ms en {Runs} ejecuciones");
        output.WriteLine($"Página con cursor: mediana {cursorMedian:F1} ms en {Runs} ejecuciones");
        output.WriteLine(string.Join(Environment.NewLine, plan));

        firstPage.Should().HaveCount(PageSize).And.Contain(item => item.UserId == viewer);
        firstMedian.Should().BeLessThan(500);
        cursorMedian.Should().BeLessThan(500);
    }

    private async Task SeedAsync(Guid viewer, string seed)
    {
        await factory.ExecuteSqlAsync($"""
            INSERT INTO feed_ascents (ascent_id, user_id, peak_id, peak_name, peak_altitude_m, ascent_date, visibility,
                moderation_status, registered_at_utc, is_deleted, last_event_at_utc, created_at_utc, updated_at_utc)
            SELECT gen_random_uuid(), md5('{seed}' || (g % {Authors}))::uuid, gen_random_uuid(), 'Pico ' || g, 3000,
                DATE '2026-07-01',
                CASE WHEN g % 10 = 0 THEN 'Private' WHEN g % 10 = 1 THEN 'FollowersOnly' ELSE 'Public' END,
                'Visible', now() - (g || ' minutes')::interval, false, now(), now(), now()
            FROM generate_series(1, {Ascents}) AS g
            """);

        await factory.ExecuteSqlAsync($"""
            INSERT INTO follows (id, follower_id, followee_id, status, requested_at_utc, accepted_at_utc, created_at_utc, updated_at_utc)
            SELECT gen_random_uuid(), '{viewer}'::uuid, md5('{seed}' || g)::uuid, 'Accepted', now(), now(), now(), now()
            FROM generate_series(0, {Followed - 1}) AS g
            """);

        await SeedTagsAsync(viewer, seed);
        await SeedOwnAsync(viewer);
        await factory.ExecuteSqlAsync("ANALYZE feed_ascents; ANALYZE follows; ANALYZE feed_ascent_companions; ANALYZE profile_directory;");
    }

    private async Task SeedTagsAsync(Guid viewer, string seed)
    {
        await factory.ExecuteSqlAsync($"""
            INSERT INTO profile_directory (user_id, visibility, last_event_at_utc, created_at_utc, updated_at_utc)
            SELECT md5('{seed}' || g)::uuid, 'Public', now(), now(), now()
            FROM generate_series(0, {Authors - 1}) AS g
            """);

        await factory.ExecuteSqlAsync($"""
            INSERT INTO feed_ascent_companions (ascent_id, user_id)
            SELECT tagged.ascent_id,
                CASE WHEN tagged.n % 100 = 0 AND k = 1 THEN '{viewer}'::uuid
                    ELSE md5('{seed}' || ((tagged.n * 7 + k * 613) % {Authors}))::uuid END
            FROM (SELECT a.ascent_id, row_number() OVER (ORDER BY a.ascent_id) AS n
                FROM feed_ascents a
                WHERE a.visibility <> 'Private'
                    AND a.user_id IN (SELECT md5('{seed}' || g)::uuid FROM generate_series(0, {Authors - 1}) AS g)) AS tagged,
                generate_series(1, 3) AS k
            WHERE tagged.n % {TaggedEvery} = 0
            """);
    }

    private Task SeedOwnAsync(Guid viewer) =>
        factory.ExecuteSqlAsync($"""
            INSERT INTO feed_ascents (ascent_id, user_id, peak_id, peak_name, peak_altitude_m, ascent_date, visibility,
                moderation_status, registered_at_utc, is_deleted, last_event_at_utc, created_at_utc, updated_at_utc)
            SELECT gen_random_uuid(), '{viewer}'::uuid, gen_random_uuid(), 'Pico propio ' || g, 3000, DATE '2026-07-01',
                CASE WHEN g % 3 = 0 THEN 'Private' ELSE 'Public' END,
                'Visible', now() - (g * 10 || ' minutes')::interval, false, now(), now(), now()
            FROM generate_series(1, {OwnAscents}) AS g
            """);

    private async Task<IReadOnlyList<FeedItemResponse>> ReadAsync(Guid viewer, FeedCursor? after)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IFeedReader reader = scope.ServiceProvider.GetRequiredService<IFeedReader>();

        return await reader.ListAsync(new FeedPageRequest(viewer, after, PageSize), CancellationToken.None);
    }

    private async Task<double> MedianMillisecondsAsync(Guid viewer, FeedCursor? after)
    {
        List<double> timings = [];

        for (int run = 0; run < Runs; run++)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            await ReadAsync(viewer, after);
            timings.Add(stopwatch.Elapsed.TotalMilliseconds);
        }

        timings.Sort();

        return timings[Runs / 2];
    }
}
