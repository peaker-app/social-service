using System.Net;
using System.Net.Http.Json;
using Common.Contracts.Users;
using FluentAssertions;
using SocialService.Application.Feed.GetFeed;
using SocialService.Application.Kudos.GetKudos;
using SocialService.Application.Users.ExportMySocialData;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class KudoEndpointsTests(SocialServiceApiFactory factory)
{
    private static readonly DateTime Base = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Give_ToAVisibleAscent_Returns204AndCounts()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid giver = Guid.CreateVersion7();

        HttpResponseMessage response = await GiveAsync(giver, ascentId);
        KudosResponse kudos = await ReadAsync(giver, ascentId);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        kudos.Count.Should().Be(1);
        kudos.HasKudoed.Should().BeTrue();
        kudos.Users.Items.Single().UserId.Should().Be(giver);
    }

    [Fact]
    public async Task Give_Twice_IsIdempotent()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid giver = Guid.CreateVersion7();

        (await GiveAsync(giver, ascentId)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GiveAsync(giver, ascentId)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await factory.CountKudosAsync(ascentId)).Should().Be(1);
    }

    [Fact]
    public async Task Give_TwoInFlight_BothSucceedWithASingleRow()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid giver = Guid.CreateVersion7();

        HttpResponseMessage[] responses = await Task.WhenAll(GiveAsync(giver, ascentId), GiveAsync(giver, ascentId));

        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.NoContent);
        (await factory.CountKudosAsync(ascentId)).Should().Be(1);
    }

    [Fact]
    public async Task Remove_IsIdempotentAndTakesTheKudoAway()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid giver = Guid.CreateVersion7();
        await GiveAsync(giver, ascentId);
        using HttpClient client = factory.CreateAuthenticatedClient(giver);

        (await client.DeleteAsync(KudosRoute(ascentId))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await client.DeleteAsync(KudosRoute(ascentId))).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await factory.CountKudosAsync(ascentId)).Should().Be(0);
    }

    [Fact]
    public async Task Give_ToYourOwnAscent_Returns400()
    {
        (Guid owner, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");

        HttpResponseMessage response = await GiveAsync(owner, ascentId);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(ProfileVisibility.Public, "Private")]
    [InlineData(ProfileVisibility.Public, "FollowersOnly")]
    [InlineData(ProfileVisibility.Private, "Public")]
    public async Task Give_ToWhatAStrangerCannotSee_Returns404(ProfileVisibility profile, string visibility)
    {
        (_, Guid ascentId) = await AscentAsync(profile, visibility);

        HttpResponseMessage response = await GiveAsync(Guid.CreateVersion7(), ascentId);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(ProfileVisibility.Public, "FollowersOnly")]
    [InlineData(ProfileVisibility.Private, "Public")]
    public async Task Give_AsAFollower_ReachesWhatOnlyFollowersSee(ProfileVisibility profile, string visibility)
    {
        (Guid owner, Guid ascentId) = await AscentAsync(profile, visibility);
        Guid follower = await AcceptedFollowerAsync(owner);

        HttpResponseMessage response = await GiveAsync(follower, ascentId);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Give_WithABlockInEitherDirection_Returns404(bool ownerBlocks)
    {
        (Guid owner, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid other = Guid.CreateVersion7();
        await factory.SeedProfileAsync(other, ProfileVisibility.Public);
        (await (ownerBlocks ? BlockAsync(owner, other) : BlockAsync(other, owner))).EnsureSuccessStatusCode();

        HttpResponseMessage response = await GiveAsync(other, ascentId);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Give_ToAnUnknownOrDeletedAscent_Returns404()
    {
        (Guid owner, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        await factory.PublishAsync(FeedEvents.Deleted(ascentId, owner, Base.AddMinutes(5)));
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.IsDeleted);

        (await GiveAsync(Guid.CreateVersion7(), ascentId)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await GiveAsync(Guid.CreateVersion7(), Guid.CreateVersion7())).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task List_NewestFirstPagedWithTheRealTotal()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid first = Guid.CreateVersion7();
        Guid second = Guid.CreateVersion7();
        await GiveAsync(first, ascentId);
        await GiveAsync(second, ascentId);
        KudosResponse page = await ReadAsync(null, ascentId, "size=1");

        page.Count.Should().Be(2);
        page.HasKudoed.Should().BeFalse();
        page.Users.Items.Single().UserId.Should().Be(second);
        page.Users.TotalPages.Should().Be(2);
    }

    [Fact]
    public async Task List_HidesWhoBlockedMeButShowsWhoIBlocked()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid me = Guid.CreateVersion7();
        Guid blockedMe = Guid.CreateVersion7();
        Guid blockedByMe = Guid.CreateVersion7();
        await factory.SeedProfileAsync(me, ProfileVisibility.Public);
        await factory.SeedProfileAsync(blockedByMe, ProfileVisibility.Public);
        await GiveAsync(blockedMe, ascentId);
        await GiveAsync(blockedByMe, ascentId);
        (await BlockAsync(blockedMe, me)).EnsureSuccessStatusCode();
        (await BlockAsync(me, blockedByMe)).EnsureSuccessStatusCode();

        KudosResponse kudos = await ReadAsync(me, ascentId);

        kudos.Count.Should().Be(2);
        kudos.Users.Items.Select(item => item.UserId).Should().BeEquivalentTo(new Guid?[] { null, blockedByMe });
    }

    [Fact]
    public async Task List_ForAnAnonymousVisitorOfAFollowersOnlyAscent_Returns404()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "FollowersOnly");
        using HttpClient visitor = factory.CreateClient();

        HttpResponseMessage response = await visitor.GetAsync(KudosRoute(ascentId));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Feed_CarriesTheKudoCountAndWhetherIGaveOne()
    {
        (Guid owner, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid follower = await AcceptedFollowerAsync(owner);
        await GiveAsync(Guid.CreateVersion7(), ascentId);
        await GiveAsync(follower, ascentId);
        using HttpClient client = factory.CreateAuthenticatedClient(follower);

        CursorPage<FeedItemResponse>? feed = await client.GetFromJsonAsync<CursorPage<FeedItemResponse>>("/api/social/feed?size=50");
        FeedItemResponse item = feed!.Items.Single(entry => entry.AscentId == ascentId);

        item.KudosCount.Should().Be(2);
        item.HasKudoed.Should().BeTrue();
    }

    [Fact]
    public async Task AscentDeleted_RemovesItsKudos()
    {
        (Guid owner, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        await GiveAsync(Guid.CreateVersion7(), ascentId);

        await factory.PublishAsync(FeedEvents.Deleted(ascentId, owner, Base.AddMinutes(5)));

        (await factory.WaitForKudoCountAsync(ascentId, 0)).Should().BeTrue();
    }

    [Fact]
    public async Task UserDeleted_RemovesTheKudosTheyGave()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid giver = Guid.CreateVersion7();
        await GiveAsync(giver, ascentId);

        await factory.PublishUserDeletedAsync(new UserDeleted
        {
            MessageId = Guid.CreateVersion7(),
            UserId = giver,
            OccurredAtUtc = DateTime.UtcNow
        });

        (await factory.WaitForKudoCountAsync(ascentId, 0)).Should().BeTrue();
    }

    [Fact]
    public async Task TurningPrivate_HidesTheKudosAndBringsThemBackWhenPublic()
    {
        (Guid owner, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid giver = Guid.CreateVersion7();
        await GiveAsync(giver, ascentId);
        using HttpClient client = factory.CreateAuthenticatedClient(giver);

        await ChangeVisibilityAsync(owner, ascentId, "Private", Base.AddMinutes(5));
        (await client.GetAsync(KudosRoute(ascentId))).StatusCode.Should().Be(HttpStatusCode.NotFound);

        await ChangeVisibilityAsync(owner, ascentId, "Public", Base.AddMinutes(10));
        (await ReadAsync(giver, ascentId)).Count.Should().Be(1);
    }

    [Fact]
    public async Task Export_IncludesTheKudosIGave()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid giver = Guid.CreateVersion7();
        await GiveAsync(giver, ascentId);
        using HttpClient client = factory.CreateAuthenticatedClient(giver);

        SocialExportResponse? export = await client.GetFromJsonAsync<SocialExportResponse>("/api/social/me/export");

        export!.Kudos.Select(kudo => kudo.AscentId).Should().Equal(ascentId);
    }

    [Fact]
    public async Task Give_WithoutAToken_Returns401()
    {
        using HttpClient anonymous = factory.CreateClient();

        HttpResponseMessage response = await anonymous.PutAsync(KudosRoute(Guid.CreateVersion7()), null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static Uri KudosRoute(Guid ascentId, string? query = null) =>
        new($"/api/social/ascents/{ascentId}/kudos{(query is null ? string.Empty : "?" + query)}", UriKind.Relative);

    private async Task<(Guid Owner, Guid AscentId)> AscentAsync(ProfileVisibility profile, string visibility)
    {
        Guid owner = Guid.CreateVersion7();
        Guid ascentId = Guid.CreateVersion7();
        await factory.SeedProfileAsync(owner, profile);
        await factory.PublishAsync(FeedEvents.Registered(ascentId, owner, visibility, Base));
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.RegisteredAtUtc is not null);

        return (owner, ascentId);
    }

    private async Task ChangeVisibilityAsync(Guid owner, Guid ascentId, string visibility, DateTime at)
    {
        await factory.PublishAsync(FeedEvents.Updated(ascentId, owner, visibility, at));
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.LastEventAtUtc == at);
    }

    private async Task<Guid> AcceptedFollowerAsync(Guid owner)
    {
        Guid follower = Guid.CreateVersion7();
        using HttpClient followerClient = factory.CreateAuthenticatedClient(follower);
        (await followerClient.PostAsJsonAsync("/api/social/follows", new { userId = owner })).EnsureSuccessStatusCode();
        using HttpClient ownerClient = factory.CreateAuthenticatedClient(owner);
        await ownerClient.PostAsync(new Uri($"/api/social/follow-requests/{follower}/accept", UriKind.Relative), null);

        return follower;
    }

    private async Task<HttpResponseMessage> GiveAsync(Guid giver, Guid ascentId)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(giver);

        return await client.PutAsync(KudosRoute(ascentId), null);
    }

    private async Task<HttpResponseMessage> BlockAsync(Guid blocker, Guid blocked)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(blocker);

        return await client.PostAsJsonAsync("/api/social/blocks", new { userId = blocked });
    }

    private async Task<KudosResponse> ReadAsync(Guid? viewer, Guid ascentId, string? query = null)
    {
        using HttpClient client = viewer is Guid id ? factory.CreateAuthenticatedClient(id) : factory.CreateClient();
        HttpResponseMessage response = await client.GetAsync(KudosRoute(ascentId, query));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<KudosResponse>())!;
    }
}
