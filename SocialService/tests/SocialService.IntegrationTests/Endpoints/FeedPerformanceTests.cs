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

    [Fact]
    public async Task Feed_WithFiftyThousandAscentsAndFiveHundredFollowed_StaysWellUnderTheBudget()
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

        firstPage.Should().HaveCount(PageSize);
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

        await factory.ExecuteSqlAsync("ANALYZE feed_ascents; ANALYZE follows;");
    }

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
