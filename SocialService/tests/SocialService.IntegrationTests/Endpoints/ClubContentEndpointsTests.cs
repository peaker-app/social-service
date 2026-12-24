using System.Net;
using System.Net.Http.Json;
using Common.Application.Pagination;
using FluentAssertions;
using SocialService.Application.Clubs;
using SocialService.Application.Feed.GetFeed;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class ClubContentEndpointsTests(SocialServiceApiFactory factory)
{
    private const string ClubsRoute = "/api/social/clubs";
    private static readonly DateTime Base = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Peaks_CountOnlyPublicAscentsOfActiveMembers()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        Guid member = await MemberAsync(club.Id);
        Guid outsider = await UserAsync();
        Guid peak = Guid.CreateVersion7();
        await RegisterAsync(owner, "Public", Base, peak);
        await RegisterAsync(member, "Public", Base.AddMinutes(1), peak);
        await RegisterAsync(member, "Public", Base.AddMinutes(2), peak);
        await RegisterAsync(member, "FollowersOnly", Base.AddMinutes(3), peak);
        await RegisterAsync(member, "Private", Base.AddMinutes(4), peak);
        await RegisterAsync(outsider, "Public", Base.AddMinutes(5), peak);

        PagedResult<ClubPeakResponse> peaks = await PeaksAsync(null, club.Id);

        peaks.Items.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            PeakId = peak,
            PeakName = "Aneto",
            PeakAltitudeMeters = 3404,
            MemberCount = 2,
            AscentCount = 3
        });
    }

    [Fact]
    public async Task Peaks_IncludeAscentsFromBeforeJoiningAndDropHiddenOrDeletedOnes()
    {
        (_, ClubDetailResponse club) = await ClubAsync("Open");
        Guid climber = await UserAsync();
        Guid before = Guid.CreateVersion7();
        Guid hidden = Guid.CreateVersion7();
        Guid deleted = Guid.CreateVersion7();
        await RegisterAsync(climber, "Public", Base, before);
        Guid hiddenAscent = await RegisterAsync(climber, "Public", Base.AddMinutes(1), hidden);
        Guid deletedAscent = await RegisterAsync(climber, "Public", Base.AddMinutes(2), deleted);
        await factory.ExecuteSqlAsync($"UPDATE feed_ascents SET moderation_status = 'Hidden' WHERE ascent_id = '{hiddenAscent}'");
        await factory.PublishAsync(FeedEvents.Deleted(deletedAscent, climber, Base.AddMinutes(3)));
        await factory.WaitForFeedAscentAsync(deletedAscent, ascent => ascent.IsDeleted);

        (await JoinAsync(climber, club.Id)).EnsureSuccessStatusCode();

        (await PeaksAsync(null, club.Id)).Items.Select(item => item.PeakId).Should().Equal(before);
    }

    [Fact]
    public async Task Peaks_RemovingTheOnlyMemberWhoClimbedAPeak_DropsIt()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        Guid member = await MemberAsync(club.Id);
        Guid peak = Guid.CreateVersion7();
        await RegisterAsync(member, "Public", Base, peak);
        (await PeaksAsync(null, club.Id)).Items.Should().ContainSingle(item => item.PeakId == peak);

        (await DeleteAsync(owner, $"{ClubsRoute}/{club.Id}/members/{member}")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await PeaksAsync(null, club.Id)).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Peaks_LeavingTheClub_StopsCounting()
    {
        (_, ClubDetailResponse club) = await ClubAsync("Open");
        Guid member = await MemberAsync(club.Id);
        await RegisterAsync(member, "Public", Base, Guid.CreateVersion7());

        (await DeleteAsync(member, $"{ClubsRoute}/{club.Id}/members/me")).EnsureSuccessStatusCode();

        (await PeaksAsync(null, club.Id)).TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Peaks_AreOrderedByMembersThenAscents()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        Guid member = await MemberAsync(club.Id);
        Guid shared = Guid.CreateVersion7();
        Guid repeated = Guid.CreateVersion7();
        await RegisterAsync(owner, "Public", Base, shared);
        await RegisterAsync(member, "Public", Base.AddMinutes(1), shared);
        await RegisterAsync(owner, "Public", Base.AddMinutes(2), repeated);
        await RegisterAsync(owner, "Public", Base.AddMinutes(3), repeated);
        await RegisterAsync(owner, "Public", Base.AddMinutes(4), repeated);

        (await PeaksAsync(null, club.Id)).Items.Select(item => item.PeakId).Should().Equal(shared, repeated);
    }

    [Fact]
    public async Task Detail_CarriesTheRealFiguresButNotOnTheCard()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Request", "Private");
        Guid peak = Guid.CreateVersion7();
        await RegisterAsync(owner, "Public", Base, peak);
        await RegisterAsync(owner, "Public", Base.AddMinutes(1), peak);
        await RegisterAsync(owner, "Public", Base.AddMinutes(2), Guid.CreateVersion7());
        await RegisterAsync(owner, "FollowersOnly", Base.AddMinutes(3), Guid.CreateVersion7());

        (await DetailAsync(owner, club.Slug)).Should().BeEquivalentTo(new { TotalAscents = 3, DistinctPeaks = 2 });
        (await DetailAsync(null, club.Slug)).Should().BeEquivalentTo(new { IsCardOnly = true, TotalAscents = 0, DistinctPeaks = 0 });
    }

    [Fact]
    public async Task PrivateClub_PeaksPeakMembersAndActivity_AreNotFoundForStrangers()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Request", "Private");
        Guid stranger = await UserAsync();
        string[] paths =
        [
            $"{ClubsRoute}/{club.Id}/peaks",
            $"{ClubsRoute}/{club.Id}/peaks/{Guid.CreateVersion7()}/members",
            $"{ClubsRoute}/{club.Id}/activity"
        ];

        foreach (string path in paths)
        {
            (await StatusAsync(null, path)).Should().Be(HttpStatusCode.NotFound, path);
            (await StatusAsync(stranger, path)).Should().Be(HttpStatusCode.NotFound, path);
            (await StatusAsync(owner, path)).Should().Be(HttpStatusCode.OK, path);
        }
    }

    [Fact]
    public async Task HiddenClub_ContentIsNotFoundExceptForItsOwner()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        await factory.ExecuteSqlAsync($"UPDATE clubs SET moderation_status = 'Hidden' WHERE id = '{club.Id}'");

        (await StatusAsync(null, $"{ClubsRoute}/{club.Id}/peaks")).Should().Be(HttpStatusCode.NotFound);
        (await StatusAsync(owner, $"{ClubsRoute}/{club.Id}/peaks")).Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PeakMembers_NameAPrivateProfileOnlyToOtherMembers()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        Guid open = await MemberAsync(club.Id);
        Guid closed = await MemberAsync(club.Id, ProfileVisibility.Private);
        Guid peak = Guid.CreateVersion7();
        await RegisterAsync(open, "Public", Base, peak);
        await RegisterAsync(closed, "Public", Base.AddMinutes(1), peak);
        await RegisterAsync(closed, "Public", Base.AddMinutes(2), peak);

        PagedResult<ClubPeakMemberResponse> forVisitor = await PeakMembersAsync(null, club.Id, peak);
        PagedResult<ClubPeakMemberResponse> forMember = await PeakMembersAsync(owner, club.Id, peak);

        forVisitor.Items.Select(item => item.UserId).Should().Equal(open);
        forMember.Items.Should().BeEquivalentTo(
            [
                new { UserId = (Guid?)closed, AscentCount = 2 },
                new { UserId = (Guid?)open, AscentCount = 1 }
            ],
            options => options.WithStrictOrdering());
        (await PeaksAsync(null, club.Id)).Items.Single().MemberCount.Should().Be(2);
    }

    [Fact]
    public async Task PeakMembers_SomeoneWhoBlockedYou_AppearsWithoutIdentity()
    {
        (_, ClubDetailResponse club) = await ClubAsync("Open");
        Guid blocker = await MemberAsync(club.Id);
        Guid viewer = await UserAsync();
        Guid peak = Guid.CreateVersion7();
        await RegisterAsync(blocker, "Public", Base, peak);
        (await BlockAsync(blocker, viewer)).EnsureSuccessStatusCode();

        PagedResult<ClubPeakMemberResponse> members = await PeakMembersAsync(viewer, club.Id, peak);

        members.Items.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            UserId = (Guid?)null,
            AscentCount = 1,
            LastAscentDate = new DateOnly(2026, 7, 1)
        });
    }

    [Fact]
    public async Task PeakMembers_OfAPeakNobodyClimbed_IsEmpty()
    {
        (_, ClubDetailResponse club) = await ClubAsync("Open");

        (await PeakMembersAsync(null, club.Id, Guid.CreateVersion7())).TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Activity_ShowsEachAscentAsItsOwnFichaWould()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        Guid open = await MemberAsync(club.Id);
        Guid closed = await MemberAsync(club.Id, ProfileVisibility.Private);
        Guid follower = await MemberAsync(club.Id);
        await FollowAsync(follower, open);
        await FollowAcceptedAsync(follower, closed);
        Dictionary<string, Guid> ascents = new()
        {
            ["open-public"] = await RegisterAsync(open, "Public", Base, Guid.CreateVersion7()),
            ["open-followers"] = await RegisterAsync(open, "FollowersOnly", Base.AddMinutes(1), Guid.CreateVersion7()),
            ["open-private"] = await RegisterAsync(open, "Private", Base.AddMinutes(2), Guid.CreateVersion7()),
            ["closed-public"] = await RegisterAsync(closed, "Public", Base.AddMinutes(3), Guid.CreateVersion7()),
            ["closed-followers"] = await RegisterAsync(closed, "FollowersOnly", Base.AddMinutes(4), Guid.CreateVersion7())
        };

        (await ActivityNamesAsync(null, club.Id, ascents)).Should().BeEquivalentTo("open-public");
        (await ActivityNamesAsync(owner, club.Id, ascents)).Should().BeEquivalentTo("open-public");
        (await ActivityNamesAsync(follower, club.Id, ascents)).Should()
            .BeEquivalentTo("open-public", "open-followers", "closed-public", "closed-followers");
        (await ActivityNamesAsync(open, club.Id, ascents)).Should().BeEquivalentTo("open-public", "open-followers", "open-private");
        (await ActivityNamesAsync(closed, club.Id, ascents)).Should()
            .BeEquivalentTo("open-public", "closed-public", "closed-followers");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Activity_HidesAscentsAcrossABlockInEitherDirection(bool memberBlocksViewer)
    {
        (_, ClubDetailResponse club) = await ClubAsync("Open");
        Guid member = await MemberAsync(club.Id);
        Guid viewer = await MemberAsync(club.Id);
        Guid ascent = await RegisterAsync(member, "Public", Base, Guid.CreateVersion7());
        (await ActivityIdsAsync(viewer, club.Id)).Should().Contain(ascent);

        (await (memberBlocksViewer ? BlockAsync(member, viewer) : BlockAsync(viewer, member))).EnsureSuccessStatusCode();

        (await ActivityIdsAsync(viewer, club.Id)).Should().NotContain(ascent);
        (await PeaksAsync(viewer, club.Id)).Items.Single().AscentCount.Should().Be(1);
    }

    [Fact]
    public async Task Activity_LeavesOutNonMembersAndHiddenProfiles()
    {
        (_, ClubDetailResponse club) = await ClubAsync("Open");
        Guid member = await MemberAsync(club.Id);
        Guid outsider = await UserAsync();
        Guid hiddenOne = await MemberAsync(club.Id);
        Guid shown = await RegisterAsync(member, "Public", Base, Guid.CreateVersion7());
        Guid outsiders = await RegisterAsync(outsider, "Public", Base.AddMinutes(1), Guid.CreateVersion7());
        Guid hidden = await RegisterAsync(hiddenOne, "Public", Base.AddMinutes(2), Guid.CreateVersion7());
        await factory.ExecuteSqlAsync($"UPDATE profile_directory SET moderation_status = 'Hidden' WHERE user_id = '{hiddenOne}'");

        IReadOnlyList<Guid> activity = await ActivityIdsAsync(null, club.Id);

        activity.Should().Contain(shown).And.NotContain([outsiders, hidden]);
        (await ActivityIdsAsync(hiddenOne, club.Id)).Should().Contain(hidden);
    }

    [Fact]
    public async Task Activity_PagesByCursorNewestFirst()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        Guid oldest = await RegisterAsync(owner, "Public", Base, Guid.CreateVersion7());
        Guid middle = await RegisterAsync(owner, "Public", Base.AddMinutes(1), Guid.CreateVersion7());
        Guid newest = await RegisterAsync(owner, "Public", Base.AddMinutes(2), Guid.CreateVersion7());
        using HttpClient client = factory.CreateClient();

        CursorPage<FeedItemResponse> first = await ActivityPageAsync(client, club.Id, "size=2");
        CursorPage<FeedItemResponse> second = await ActivityPageAsync(client, club.Id, $"size=2&cursor={first.NextCursor}");

        first.Items.Select(item => item.AscentId).Should().Equal(newest, middle);
        second.Items.Select(item => item.AscentId).Should().Equal(oldest);
        second.NextCursor.Should().BeNull();
    }

    [Fact]
    public async Task Activity_WithABadCursor_Returns400()
    {
        (_, ClubDetailResponse club) = await ClubAsync("Open");

        (await StatusAsync(null, $"{ClubsRoute}/{club.Id}/activity?cursor=nope")).Should().Be(HttpStatusCode.BadRequest);
    }

    private static string Token() => Guid.NewGuid().ToString("N")[..8];

    private async Task<Guid> UserAsync(ProfileVisibility visibility = ProfileVisibility.Public)
    {
        Guid user = Guid.CreateVersion7();
        await factory.SeedProfileAsync(user, visibility);

        return user;
    }

    private async Task<(Guid Owner, ClubDetailResponse Club)> ClubAsync(string joinPolicy, string visibility = "Public")
    {
        Guid owner = await UserAsync();
        using HttpClient client = factory.CreateAuthenticatedClient(owner);
        HttpResponseMessage response = await client.PostAsJsonAsync(ClubsRoute, new { name = $"Club {Token()}", visibility, joinPolicy });
        response.EnsureSuccessStatusCode();

        return (owner, (await response.Content.ReadFromJsonAsync<ClubDetailResponse>())!);
    }

    private async Task<Guid> MemberAsync(Guid clubId, ProfileVisibility visibility = ProfileVisibility.Public)
    {
        Guid user = await UserAsync(visibility);
        (await JoinAsync(user, clubId)).EnsureSuccessStatusCode();

        return user;
    }

    private async Task<Guid> RegisterAsync(Guid userId, string visibility, DateTime at, Guid peakId)
    {
        Guid ascentId = Guid.CreateVersion7();
        await factory.PublishAsync(FeedEvents.Registered(ascentId, userId, visibility, at, peakId: peakId));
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

    private async Task<HttpResponseMessage> JoinAsync(Guid user, Guid clubId) => await PostAsync(user, $"{ClubsRoute}/{clubId}/members");

    private async Task<HttpResponseMessage> BlockAsync(Guid blocker, Guid blocked) =>
        await PostAsync(blocker, "/api/social/blocks", new { userId = blocked });

    private async Task<HttpResponseMessage> PostAsync(Guid user, string path, object? body = null)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        return body is null ? await client.PostAsync(path, null) : await client.PostAsJsonAsync(path, body);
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

    private async Task<T> GetAsync<T>(Guid? user, string path)
    {
        using HttpClient client = ClientFor(user);

        return (await client.GetFromJsonAsync<T>(path))!;
    }

    private Task<ClubDetailResponse> DetailAsync(Guid? user, string slug) => GetAsync<ClubDetailResponse>(user, $"{ClubsRoute}/{slug}");

    private Task<PagedResult<ClubPeakResponse>> PeaksAsync(Guid? user, Guid clubId) =>
        GetAsync<PagedResult<ClubPeakResponse>>(user, $"{ClubsRoute}/{clubId}/peaks?page=1&size=50");

    private Task<PagedResult<ClubPeakMemberResponse>> PeakMembersAsync(Guid? user, Guid clubId, Guid peakId) =>
        GetAsync<PagedResult<ClubPeakMemberResponse>>(user, $"{ClubsRoute}/{clubId}/peaks/{peakId}/members?page=1&size=50");

    private async Task<IReadOnlyList<Guid>> ActivityIdsAsync(Guid? user, Guid clubId) =>
        [.. (await GetAsync<CursorPage<FeedItemResponse>>(user, $"{ClubsRoute}/{clubId}/activity?size=50")).Items.Select(item => item.AscentId)];

    private async Task<IReadOnlyList<string>> ActivityNamesAsync(Guid? user, Guid clubId, Dictionary<string, Guid> ascents)
    {
        IReadOnlyList<Guid> ids = await ActivityIdsAsync(user, clubId);

        return [.. ascents.Where(entry => ids.Contains(entry.Value)).Select(entry => entry.Key)];
    }

    private static async Task<CursorPage<FeedItemResponse>> ActivityPageAsync(HttpClient client, Guid clubId, string query)
    {
        HttpResponseMessage response = await client.GetAsync($"{ClubsRoute}/{clubId}/activity?{query}");
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<CursorPage<FeedItemResponse>>())!;
    }
}
