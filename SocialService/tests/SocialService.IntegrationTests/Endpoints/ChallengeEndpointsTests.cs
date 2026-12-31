using System.Net;
using System.Net.Http.Json;
using Common.Application.Pagination;
using Common.Contracts.Ascents;
using Common.Contracts.Users;
using FluentAssertions;
using SocialService.Application.Challenges;
using SocialService.Application.Clubs;
using SocialService.Application.Feed.GetFeed;
using SocialService.Application.Notifications.GetMyNotifications;
using SocialService.Application.Users.ExportMySocialData;
using SocialService.Domain.Challenges;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class ChallengeEndpointsTests(SocialServiceApiFactory factory)
{
    private const string AdminRoute = "/api/admin/social/challenges";
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task Publish_AsAdmin_CreatesTheChallengeAndAnyoneSeesItWhenItsMonthComes()
    {
        DateOnly nextMonth = Today.AddMonths(1);
        using HttpClient admin = factory.CreateAdminClient(Guid.CreateVersion7());

        HttpResponseMessage response = await admin.PostAsJsonAsync(AdminRoute, new
        {
            year = nextMonth.Year,
            month = nextMonth.Month,
            kind = "PeaksAboveAltitude",
            target = 3,
            minAltitudeMeters = 3000
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        Guid id = (await response.Content.ReadFromJsonAsync<Guid>())!;
        ChallengeResponse listed = (await ListAsync(null)).Single(item => item.Challenge.Id == id);
        listed.Challenge.Should().BeEquivalentTo(new
        {
            Kind = "PeaksAboveAltitude",
            Target = 3,
            MinAltitudeMeters = (int?)3000,
            StartsOn = new DateOnly(nextMonth.Year, nextMonth.Month, 1)
        });
        listed.Me.Should().BeNull();
    }

    [Fact]
    public async Task Publish_WithoutTheAdminRole_Returns403()
    {
        using HttpClient client = factory.CreateAuthenticatedClient(Guid.CreateVersion7());

        HttpResponseMessage response = await client.PostAsJsonAsync(AdminRoute, new { year = Today.Year, month = Today.Month, kind = "Ascents", target = 3 });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("Mountains", 3, null, "Challenge.KindInvalid")]
    [InlineData("Ascents", 0, null, "Challenge.TargetOutOfRange")]
    [InlineData("Ascents", 3, 3000, "Challenge.AltitudeRequired")]
    [InlineData("PeaksAboveAltitude", 3, null, "Challenge.AltitudeRequired")]
    [InlineData("PeaksAboveAltitude", 3, 9000, "Challenge.AltitudeOutOfRange")]
    public async Task Publish_WithAnInvalidGoal_Returns400WithItsCode(string kind, int target, int? altitude, string code)
    {
        using HttpClient admin = factory.CreateAdminClient(Guid.CreateVersion7());

        HttpResponseMessage response = await admin.PostAsJsonAsync(AdminRoute, new
        {
            year = Today.Year,
            month = Today.Month,
            kind,
            target,
            minAltitudeMeters = altitude
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain(code);
    }

    [Fact]
    public async Task Publish_ForAPastMonth_Returns400()
    {
        DateOnly lastMonth = Today.AddMonths(-1);
        using HttpClient admin = factory.CreateAdminClient(Guid.CreateVersion7());

        HttpResponseMessage response = await admin.PostAsJsonAsync(AdminRoute, new { year = lastMonth.Year, month = lastMonth.Month, kind = "Ascents", target = 3 });

        (await response.Content.ReadAsStringAsync()).Should().Contain("Challenge.MonthInPast");
    }

    [Fact]
    public async Task Publish_TheEleventhOfAMonth_Returns409()
    {
        DateOnly farMonth = Today.AddMonths(30);
        using HttpClient admin = factory.CreateAdminClient(Guid.CreateVersion7());

        for (int index = 1; index <= Challenge.MaxPerMonth; index++)
        {
            (await admin.PostAsJsonAsync(AdminRoute, new { year = farMonth.Year, month = farMonth.Month, kind = "Ascents", target = index }))
                .EnsureSuccessStatusCode();
        }

        HttpResponseMessage response = await admin.PostAsJsonAsync(AdminRoute, new { year = farMonth.Year, month = farMonth.Month, kind = "Ascents", target = 50 });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Challenge.MonthFull");
    }

    [Fact]
    public async Task Amend_OnlyBeforeTheMonthStartsAndWithdrawHidesIt()
    {
        Guid current = await factory.SeedChallengeAsync(new ChallengeGoal(ChallengeKind.Ascents, 3, null));
        Guid upcoming = await factory.SeedChallengeAsync(new ChallengeGoal(ChallengeKind.Ascents, 3, null), Today.AddMonths(2));
        using HttpClient admin = factory.CreateAdminClient(Guid.CreateVersion7());

        (await admin.PutAsJsonAsync($"{AdminRoute}/{current}", new { target = 5 })).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await admin.PutAsJsonAsync($"{AdminRoute}/{upcoming}", new { target = 5 })).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await admin.DeleteAsync(new Uri($"{AdminRoute}/{current}", UriKind.Relative))).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await ListAsync(null)).Should().NotContain(item => item.Challenge.Id == current);
        PagedResult<AdminChallengeResponse> all = (await admin.GetFromJsonAsync<PagedResult<AdminChallengeResponse>>($"{AdminRoute}?size=100"))!;
        all.Items.Single(item => item.Challenge.Id == current).Status.Should().Be("Withdrawn");
        all.Items.Single(item => item.Challenge.Id == upcoming).Challenge.Target.Should().Be(5);
    }

    [Fact]
    public async Task Join_TwiceReturns409AndLeavingRemovesTheParticipation()
    {
        Guid me = await UserAsync();
        Guid challenge = await factory.SeedChallengeAsync(new ChallengeGoal(ChallengeKind.Ascents, 3, null));

        (await JoinAsync(me, challenge)).StatusCode.Should().Be(HttpStatusCode.Created);
        (await JoinAsync(me, challenge)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ListAsync(me)).Single(item => item.Challenge.Id == challenge).Me!.Progress.Should().Be(0);

        using HttpClient client = factory.CreateAuthenticatedClient(me);
        (await client.DeleteAsync(new Uri($"/api/social/challenges/{challenge}/participants/me", UriKind.Relative)))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ListAsync(me)).Single(item => item.Challenge.Id == challenge).Me.Should().BeNull();
    }

    [Fact]
    public async Task Join_SeveralRequestsInFlight_LeaveOneParticipationAndTheRestConflict()
    {
        Guid me = await UserAsync();
        Guid challenge = await factory.SeedChallengeAsync(new ChallengeGoal(ChallengeKind.Ascents, 3, null));

        HttpResponseMessage[] responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => JoinAsync(me, challenge)));

        responses.Count(response => response.StatusCode == HttpStatusCode.Created).Should().Be(1);
        responses.Count(response => response.StatusCode == HttpStatusCode.Conflict).Should().Be(5);
    }

    [Fact]
    public async Task Progress_CountsPublicAscentsFromJoiningAndAwardsAPermanentBadgeWithANotice()
    {
        Guid me = await UserAsync();
        Guid challenge = await factory.SeedChallengeAsync(new ChallengeGoal(ChallengeKind.Ascents, 2, null));
        (await JoinAsync(me, challenge)).EnsureSuccessStatusCode();

        await RegisterAsync(me, "Public", Today.AddDays(-1));
        await RegisterAsync(me, "FollowersOnly", Today);
        Guid first = await RegisterAsync(me, "Public", Today);
        (await MyProgressAsync(me, challenge)).Progress.Should().Be(1);

        await RegisterAsync(me, "Public", Today);
        (await WaitForBadgeAsync(me, challenge)).Should().BeTrue();
        (await NoticesAsync(me)).Should().ContainSingle(notice => notice.Type == "ChallengeCompleted" && notice.SubjectId == challenge);

        await factory.PublishAsync(FeedEvents.Deleted(first, me, DateTime.UtcNow));
        await factory.WaitForFeedAscentAsync(first, ascent => ascent.IsDeleted);

        MyChallengeResponse mine = await MyProgressAsync(me, challenge);
        mine.Progress.Should().Be(1);
        mine.BadgeEarnedAtUtc.Should().NotBeNull();
        (await BadgesAsync(me, me)).Should().ContainSingle(badge => badge.Challenge.Id == challenge);
    }

    [Fact]
    public async Task Join_WithTheGoalAlreadyReachedToday_AwardsTheBadgeAtOnce()
    {
        Guid me = await UserAsync();
        Guid challenge = await factory.SeedChallengeAsync(new ChallengeGoal(ChallengeKind.DistinctPeaks, 1, null));
        await RegisterAsync(me, "Public", Today);

        (await JoinAsync(me, challenge)).EnsureSuccessStatusCode();

        (await MyProgressAsync(me, challenge)).BadgeEarnedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task Progress_DistinctAltitudeAndNewPeaks_FollowTheirRules()
    {
        Guid me = await UserAsync();
        Guid aneto = Guid.CreateVersion7();
        Guid hill = Guid.CreateVersion7();
        Guid distinct = await factory.SeedChallengeAsync(new ChallengeGoal(ChallengeKind.DistinctPeaks, 10, null));
        Guid above = await factory.SeedChallengeAsync(new ChallengeGoal(ChallengeKind.PeaksAboveAltitude, 10, 3000));
        Guid fresh = await factory.SeedChallengeAsync(new ChallengeGoal(ChallengeKind.NewPeaks, 10, null));
        await RegisterAsync(me, "Private", new DateOnly(Today.Year, Today.Month, 1).AddMonths(-2), aneto, 3404);
        foreach (Guid challenge in new[] { distinct, above, fresh })
        {
            (await JoinAsync(me, challenge)).EnsureSuccessStatusCode();
        }

        await RegisterAsync(me, "Public", Today, aneto, 3404);
        await RegisterAsync(me, "Public", Today, aneto, 3404);
        await RegisterAsync(me, "Public", Today, hill, 2000);

        (await MyProgressAsync(me, distinct)).Progress.Should().Be(2);
        (await MyProgressAsync(me, above)).Progress.Should().Be(1);
        (await MyProgressAsync(me, fresh)).Progress.Should().Be(1);
    }

    [Fact]
    public async Task Club_ShowsItsMembersWithThePrivacyRuleAndCountsEveryone()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync();
        Guid hidden = await UserAsync(ProfileVisibility.Private);
        Guid blocker = await UserAsync();
        Guid outsider = await UserAsync();
        Guid challenge = await factory.SeedChallengeAsync(new ChallengeGoal(ChallengeKind.Ascents, 1, null));
        foreach (Guid member in new[] { hidden, blocker })
        {
            (await PostAsync(member, $"/api/social/clubs/{club.Id}/members")).EnsureSuccessStatusCode();
        }

        foreach (Guid participant in new[] { owner, hidden, blocker, outsider })
        {
            (await JoinAsync(participant, challenge)).EnsureSuccessStatusCode();
        }

        await RegisterAsync(owner, "Public", Today);
        (await WaitForBadgeAsync(owner, challenge)).Should().BeTrue();
        (await PostAsync(blocker, "/api/social/blocks", new { userId = owner })).EnsureSuccessStatusCode();

        ClubChallengeResponse summary = (await GetAsync<List<ClubChallengeResponse>>(null, $"/api/social/clubs/{club.Id}/challenges"))
            .Single(item => item.Challenge.Id == challenge);
        summary.Members.Should().Be(3);
        summary.Completed.Should().Be(1);

        string members = $"/api/social/clubs/{club.Id}/challenges/{challenge}/members";
        PagedResult<ClubChallengeMemberResponse> anonymous = await GetAsync<PagedResult<ClubChallengeMemberResponse>>(null, members);
        anonymous.Items.Select(item => item.UserId).Should().BeEquivalentTo(new Guid?[] { owner, blocker });
        anonymous.Items[0].UserId.Should().Be(owner);

        PagedResult<ClubChallengeMemberResponse> asOwner = await GetAsync<PagedResult<ClubChallengeMemberResponse>>(owner, members);
        asOwner.Items.Select(item => item.UserId).Should().BeEquivalentTo(new Guid?[] { owner, hidden, null });
    }

    [Fact]
    public async Task Badges_OfAClosedProfile_AreOnlyForItsFollowers()
    {
        Guid me = await UserAsync(ProfileVisibility.Private);
        Guid follower = await UserAsync();
        Guid challenge = await factory.SeedChallengeAsync(new ChallengeGoal(ChallengeKind.Ascents, 1, null));
        (await JoinAsync(me, challenge)).EnsureSuccessStatusCode();
        await RegisterAsync(me, "Public", Today);
        (await WaitForBadgeAsync(me, challenge)).Should().BeTrue();
        (await PostAsync(follower, "/api/social/follows", new { userId = me })).EnsureSuccessStatusCode();
        (await PostAsync(me, $"/api/social/follow-requests/{follower}/accept")).EnsureSuccessStatusCode();

        using HttpClient anonymous = factory.CreateClient();
        (await anonymous.GetAsync($"/api/social/users/{me}/badges")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await BadgesAsync(follower, me)).Should().ContainSingle();
    }

    [Fact]
    public async Task ExportAndDeletion_CoverParticipationsAndBadges()
    {
        Guid me = await UserAsync();
        Guid challenge = await factory.SeedChallengeAsync(new ChallengeGoal(ChallengeKind.Ascents, 1, null));
        (await JoinAsync(me, challenge)).EnsureSuccessStatusCode();
        await RegisterAsync(me, "Public", Today);
        (await WaitForBadgeAsync(me, challenge)).Should().BeTrue();

        SocialExportResponse export = await GetAsync<SocialExportResponse>(me, "/api/social/me/export");
        export.Challenges.Should().ContainSingle(item => item.Challenge.Id == challenge);
        export.Badges.Should().ContainSingle(item => item.Challenge.Id == challenge);

        await factory.PublishUserDeletedAsync(new UserDeleted { MessageId = Guid.CreateVersion7(), UserId = me, OccurredAtUtc = DateTime.UtcNow });
        await factory.WaitForTombstoneAsync(me);

        (await ListAsync(null)).Single(item => item.Challenge.Id == challenge).Participants.Should().Be(0);
    }

    private async Task<Guid> UserAsync(ProfileVisibility visibility = ProfileVisibility.Public)
    {
        Guid userId = Guid.CreateVersion7();
        await factory.SeedProfileAsync(userId, visibility);

        return userId;
    }

    private async Task<(Guid Owner, ClubDetailResponse Club)> ClubAsync()
    {
        Guid owner = await UserAsync();
        HttpResponseMessage response = await PostAsync(owner, "/api/social/clubs", new
        {
            name = $"Retos {Guid.NewGuid().ToString("N")[..8]}",
            visibility = "Public",
            joinPolicy = "Open"
        });
        response.EnsureSuccessStatusCode();

        return (owner, (await response.Content.ReadFromJsonAsync<ClubDetailResponse>())!);
    }

    private async Task<Guid> RegisterAsync(Guid userId, string visibility, DateOnly ascentDate, Guid? peakId = null, int altitude = 3404)
    {
        Guid ascentId = Guid.CreateVersion7();
        AscentRegistered registered = FeedEvents.Registered(ascentId, userId, visibility, DateTime.UtcNow) with
        {
            AscentDate = ascentDate,
            PeakId = peakId ?? Guid.CreateVersion7(),
            PeakAltitudeM = altitude
        };
        await factory.PublishAsync(registered);
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.RegisteredAtUtc is not null);

        return ascentId;
    }

    private async Task<HttpResponseMessage> JoinAsync(Guid userId, Guid challengeId) =>
        await PostAsync(userId, $"/api/social/challenges/{challengeId}/participants");

    private async Task<HttpResponseMessage> PostAsync(Guid userId, string path, object? body = null)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(userId);

        return body is null ? await client.PostAsync(new Uri(path, UriKind.Relative), null) : await client.PostAsJsonAsync(path, body);
    }

    private async Task<T> GetAsync<T>(Guid? userId, string path)
    {
        using HttpClient client = userId is Guid id ? factory.CreateAuthenticatedClient(id) : factory.CreateClient();

        return (await client.GetFromJsonAsync<T>(path))!;
    }

    private Task<List<ChallengeResponse>> ListAsync(Guid? userId) => GetAsync<List<ChallengeResponse>>(userId, "/api/social/challenges");

    private async Task<MyChallengeResponse> MyProgressAsync(Guid userId, Guid challengeId) =>
        (await ListAsync(userId)).Single(item => item.Challenge.Id == challengeId).Me!;

    private Task<List<BadgeResponse>> BadgesAsync(Guid viewerId, Guid userId) =>
        GetAsync<List<BadgeResponse>>(viewerId, $"/api/social/users/{userId}/badges");

    private async Task<IReadOnlyList<NotificationResponse>> NoticesAsync(Guid userId) =>
        (await GetAsync<CursorPage<NotificationResponse>>(userId, "/api/social/notifications?size=50")).Items;

    private async Task<bool> WaitForBadgeAsync(Guid userId, Guid challengeId)
    {
        for (int attempt = 0; attempt < 40; attempt++)
        {
            if ((await MyProgressAsync(userId, challengeId)).BadgeEarnedAtUtc is not null)
            {
                return true;
            }

            await Task.Delay(250);
        }

        return false;
    }
}
