using System.Net;
using System.Net.Http.Json;
using Common.Contracts.Ascents;
using Common.Contracts.Users;
using FluentAssertions;
using SocialService.Application.Feed.GetFeed;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class FeedEndpointsTests(SocialServiceApiFactory factory)
{
    private static readonly DateTime Base = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Feed_ShowsPublicAndFollowersOnlyOfFollowedPeopleAndNothingFromStrangers()
    {
        (Guid me, Guid followed) = await FollowingAsync();
        Guid stranger = Guid.CreateVersion7();
        Guid publicOne = await RegisterAsync(followed, "Public", Base);
        Guid followersOnly = await RegisterAsync(followed, "FollowersOnly", Base.AddMinutes(1));
        Guid privateOne = await RegisterAsync(followed, "Private", Base.AddMinutes(2));
        Guid strangers = await RegisterAsync(stranger, "Public", Base.AddMinutes(3));

        IReadOnlyList<Guid> feed = await FeedIdsAsync(me);

        feed.Should().Equal(followersOnly, publicOne);
        feed.Should().NotContain([privateOne, strangers]);
    }

    [Fact]
    public async Task Feed_MixesMyOwnAscentsWhateverTheirVisibilityByRegistration()
    {
        (Guid me, Guid followed) = await FollowingAsync();
        Guid minePrivate = await RegisterAsync(me, "Private", Base);
        Guid theirs = await RegisterAsync(followed, "Public", Base.AddMinutes(1));
        Guid mineForFollowers = await RegisterAsync(me, "FollowersOnly", Base.AddMinutes(2));
        Guid minePublic = await RegisterAsync(me, "Public", Base.AddMinutes(3));

        (await FeedIdsAsync(me)).Should().Equal(minePublic, mineForFollowers, theirs, minePrivate);
    }

    [Fact]
    public async Task Feed_MyPrivateAscent_StaysOutOfMyFollowersFeed()
    {
        (Guid follower, Guid me) = await FollowingAsync();
        Guid minePrivate = await RegisterAsync(me, "Private", Base);

        (await FeedIdsAsync(me)).Should().Equal(minePrivate);
        (await FeedIdsAsync(follower)).Should().NotContain(minePrivate);
    }

    [Fact]
    public async Task Feed_WithoutAnyoneFollowed_ShowsMyOwnAscents()
    {
        Guid me = Guid.CreateVersion7();
        Guid mine = await RegisterAsync(me, "Public", Base);

        (await FeedIdsAsync(me)).Should().Equal(mine);
    }

    [Fact]
    public async Task Feed_MyDeletedOrModeratedAscent_LeavesOnTheNextRead()
    {
        Guid me = Guid.CreateVersion7();
        Guid kept = await RegisterAsync(me, "Public", Base);
        Guid deleted = await RegisterAsync(me, "Public", Base.AddMinutes(1));
        Guid moderated = await RegisterAsync(me, "Public", Base.AddMinutes(2));

        await factory.PublishAsync(FeedEvents.Deleted(deleted, me, Base.AddMinutes(5)));
        await factory.WaitForFeedAscentAsync(deleted, ascent => ascent.IsDeleted);
        await factory.ExecuteSqlAsync($"UPDATE feed_ascents SET moderation_status = 'Hidden' WHERE ascent_id = '{moderated}'");

        (await FeedIdsAsync(me)).Should().Equal(kept);
    }

    [Fact]
    public async Task Feed_PagesMineAndTheirsByCursorWithoutDuplicates()
    {
        (Guid me, Guid followed) = await FollowingAsync();
        Guid first = await RegisterAsync(me, "Private", Base);
        Guid second = await RegisterAsync(followed, "Public", Base);
        Guid third = await RegisterAsync(me, "Public", Base.AddMinutes(1));
        Guid fourth = await RegisterAsync(followed, "Public", Base.AddMinutes(2));
        using HttpClient client = factory.CreateAuthenticatedClient(me);

        CursorPage<FeedItemResponse> newest = await PageAsync(client, "size=3");
        CursorPage<FeedItemResponse> oldest = await PageAsync(client, $"size=3&cursor={newest.NextCursor}");

        newest.Items.Select(item => item.AscentId).Should().Equal(fourth, third, second);
        oldest.Items.Select(item => item.AscentId).Should().Equal(first);
        oldest.NextCursor.Should().BeNull();
    }

    [Fact]
    public async Task Feed_PagesByCursorWithoutDuplicatesWhenSomethingNewArrives()
    {
        (Guid me, Guid followed) = await FollowingAsync();
        Guid oldest = await RegisterAsync(followed, "Public", Base);
        Guid middle = await RegisterAsync(followed, "Public", Base.AddMinutes(1));
        Guid newest = await RegisterAsync(followed, "Public", Base.AddMinutes(2));
        using HttpClient client = factory.CreateAuthenticatedClient(me);

        CursorPage<FeedItemResponse> first = await PageAsync(client, "size=2");
        await RegisterAsync(followed, "Public", Base.AddMinutes(3));
        CursorPage<FeedItemResponse> second = await PageAsync(client, $"size=2&cursor={first.NextCursor}");

        first.Items.Select(item => item.AscentId).Should().Equal(newest, middle);
        second.Items.Select(item => item.AscentId).Should().Equal(oldest);
        second.NextCursor.Should().BeNull();
    }

    [Fact]
    public async Task Feed_ItemCarriesThePeakTheDateAndZeroedCounters()
    {
        (Guid me, Guid followed) = await FollowingAsync();
        Guid ascentId = await RegisterAsync(followed, "FollowersOnly", Base);
        using HttpClient client = factory.CreateAuthenticatedClient(me);

        FeedItemResponse item = (await PageAsync(client, "size=20")).Items.Single(entry => entry.AscentId == ascentId);

        item.Should().BeEquivalentTo(new
        {
            UserId = followed,
            PeakName = "Aneto",
            PeakAltitudeMeters = 3404,
            Visibility = "FollowersOnly",
            RegisteredAtUtc = Base,
            KudosCount = 0,
            CommentCount = 0,
            HasKudoed = false
        });
    }

    [Fact]
    public async Task Feed_WithoutAnyoneFollowed_IsEmpty()
    {
        using HttpClient client = factory.CreateAuthenticatedClient(Guid.CreateVersion7());

        CursorPage<FeedItemResponse> page = await PageAsync(client, "size=20");

        page.Items.Should().BeEmpty();
        page.NextCursor.Should().BeNull();
    }

    [Theory]
    [InlineData("cursor=%25%25%25")]
    [InlineData("size=51")]
    [InlineData("size=0")]
    public async Task Feed_WithInvalidPaging_Returns400(string query)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(Guid.CreateVersion7());

        HttpResponseMessage response = await client.GetAsync($"/api/social/feed?{query}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Feed_WithoutAToken_Returns401()
    {
        using HttpClient anonymous = factory.CreateClient();

        HttpResponseMessage response = await anonymous.GetAsync("/api/social/feed");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Feed_AnAscentTurnedPrivate_LeavesOnTheNextRead()
    {
        (Guid me, Guid followed) = await FollowingAsync();
        Guid ascentId = await RegisterAsync(followed, "Public", Base);

        await factory.PublishAsync(FeedEvents.Updated(ascentId, followed, "Private", Base.AddMinutes(5)));
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.LastEventAtUtc == Base.AddMinutes(5));

        (await FeedIdsAsync(me)).Should().NotContain(ascentId);
    }

    [Fact]
    public async Task Feed_AfterUnfollowing_LeavesOnTheNextRead()
    {
        (Guid me, Guid followed) = await FollowingAsync();
        Guid ascentId = await RegisterAsync(followed, "Public", Base);
        using HttpClient client = factory.CreateAuthenticatedClient(me);

        (await client.DeleteAsync(new Uri($"/api/social/follows/{followed}", UriKind.Relative))).EnsureSuccessStatusCode();

        (await FeedIdsAsync(me)).Should().NotContain(ascentId);
    }

    [Fact]
    public async Task Feed_AfterBeingRemovedAsFollower_LeavesOnTheNextRead()
    {
        (Guid me, Guid followed) = await FollowingAsync();
        Guid ascentId = await RegisterAsync(followed, "Public", Base);
        using HttpClient followedClient = factory.CreateAuthenticatedClient(followed);

        (await followedClient.DeleteAsync(new Uri($"/api/social/followers/{me}", UriKind.Relative))).EnsureSuccessStatusCode();

        (await FeedIdsAsync(me)).Should().NotContain(ascentId);
    }

    [Fact]
    public async Task Feed_AfterABlock_LeavesOnTheNextRead()
    {
        (Guid me, Guid followed) = await FollowingAsync();
        Guid ascentId = await RegisterAsync(followed, "Public", Base);
        using HttpClient followedClient = factory.CreateAuthenticatedClient(followed);

        (await followedClient.PostAsJsonAsync("/api/social/blocks", new { userId = me })).EnsureSuccessStatusCode();

        (await FeedIdsAsync(me)).Should().NotContain(ascentId);
    }

    [Fact]
    public async Task Feed_WhenTheFollowedProfileTurnsPrivate_KeepsShowingItToTheFollower()
    {
        (Guid me, Guid followed) = await FollowingAsync();
        Guid ascentId = await RegisterAsync(followed, "Public", Base);

        await factory.PublishAsync(FeedEvents.ProfileBecomes(followed, "Private"));
        await factory.WaitForProfileVisibilityAsync(followed, ProfileVisibility.Private);

        (await FeedIdsAsync(me)).Should().Contain(ascentId);
    }

    [Fact]
    public async Task Feed_DeletedBeforeRegistered_NeverAppears()
    {
        (Guid me, Guid followed) = await FollowingAsync();
        Guid ascentId = Guid.CreateVersion7();

        await factory.PublishAsync(FeedEvents.Deleted(ascentId, followed, Base.AddMinutes(5)));
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.IsDeleted);
        await factory.PublishAsync(FeedEvents.Registered(ascentId, followed, "Public", Base));
        await Task.Delay(TimeSpan.FromSeconds(1));

        (await FeedIdsAsync(me)).Should().NotContain(ascentId);
    }

    [Fact]
    public async Task Feed_UpdatedBeforeRegistered_EndsWithTheNewerVisibility()
    {
        (Guid me, Guid followed) = await FollowingAsync();
        Guid ascentId = Guid.CreateVersion7();

        await factory.PublishAsync(FeedEvents.Updated(ascentId, followed, "Private", Base.AddMinutes(5)));
        await factory.WaitForFeedAscentAsync(ascentId, _ => true);
        await factory.PublishAsync(FeedEvents.Registered(ascentId, followed, "Public", Base));
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.RegisteredAtUtc is not null);

        (await FeedIdsAsync(me)).Should().NotContain(ascentId);
    }

    [Fact]
    public async Task Feed_TheSameEventTwice_IsProjectedOnce()
    {
        (Guid me, Guid followed) = await FollowingAsync();
        Guid ascentId = Guid.CreateVersion7();
        AscentRegistered registered = FeedEvents.Registered(ascentId, followed, "Public", Base);

        await factory.PublishAsync(registered);
        await factory.PublishAsync(registered);
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.RegisteredAtUtc is not null);

        (await FeedIdsAsync(me)).Count(id => id == ascentId).Should().Be(1);
    }

    [Fact]
    public async Task Feed_AReplayedOldAscent_IsOrderedByItsOriginalRegistration()
    {
        (Guid me, Guid followed) = await FollowingAsync();
        Guid recent = await RegisterAsync(followed, "Public", Base);
        Guid old = Guid.CreateVersion7();

        await factory.PublishAsync(FeedEvents.Registered(old, followed, "Public", Base.AddDays(1), registeredAt: Base.AddYears(-1)));
        await factory.WaitForFeedAscentAsync(old, ascent => ascent.RegisteredAtUtc is not null);

        (await FeedIdsAsync(me)).Should().Equal(recent, old);
    }

    [Fact]
    public async Task Feed_APeakRename_ReachesTheEntries()
    {
        (Guid me, Guid followed) = await FollowingAsync();
        Guid peakId = Guid.CreateVersion7();
        Guid ascentId = Guid.CreateVersion7();
        await factory.PublishAsync(FeedEvents.Registered(ascentId, followed, "Public", Base, peakId: peakId));
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.RegisteredAtUtc is not null);

        await factory.PublishAsync(FeedEvents.Renamed(peakId, "Pico de Aneto"));
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.PeakName == "Pico de Aneto");
        using HttpClient client = factory.CreateAuthenticatedClient(me);

        (await PageAsync(client, "size=20")).Items.Single(item => item.AscentId == ascentId).PeakName.Should().Be("Pico de Aneto");
    }

    [Fact]
    public async Task Feed_WhenTheAuthorIsDeleted_LeavesTheFeed()
    {
        (Guid me, Guid followed) = await FollowingAsync();
        Guid ascentId = await RegisterAsync(followed, "Public", Base);

        await factory.PublishUserDeletedAsync(new UserDeleted { MessageId = Guid.CreateVersion7(), UserId = followed, OccurredAtUtc = DateTime.UtcNow });
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.IsDeleted);

        (await FeedIdsAsync(me)).Should().NotContain(ascentId);
    }

    private async Task<(Guid Me, Guid Followed)> FollowingAsync()
    {
        Guid me = Guid.CreateVersion7();
        Guid followed = Guid.CreateVersion7();
        await factory.SeedProfileAsync(me, ProfileVisibility.Public);
        await factory.SeedProfileAsync(followed, ProfileVisibility.Public);
        using HttpClient client = factory.CreateAuthenticatedClient(me);
        (await client.PostAsJsonAsync("/api/social/follows", new { userId = followed })).EnsureSuccessStatusCode();

        return (me, followed);
    }

    private async Task<Guid> RegisterAsync(Guid userId, string visibility, DateTime at)
    {
        Guid ascentId = Guid.CreateVersion7();
        await factory.PublishAsync(FeedEvents.Registered(ascentId, userId, visibility, at));
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.RegisteredAtUtc is not null);

        return ascentId;
    }

    private async Task<IReadOnlyList<Guid>> FeedIdsAsync(Guid viewerId)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(viewerId);

        return [.. (await PageAsync(client, "size=50")).Items.Select(item => item.AscentId)];
    }

    private static async Task<CursorPage<FeedItemResponse>> PageAsync(HttpClient client, string query)
    {
        HttpResponseMessage response = await client.GetAsync($"/api/social/feed?{query}");
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<CursorPage<FeedItemResponse>>())!;
    }
}
