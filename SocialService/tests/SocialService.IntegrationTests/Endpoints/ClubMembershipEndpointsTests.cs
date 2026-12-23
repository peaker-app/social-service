using System.Net;
using System.Net.Http.Json;
using Common.Application.Pagination;
using Common.Contracts.Users;
using FluentAssertions;
using SocialService.Application.Clubs;
using SocialService.Application.Clubs.JoinClub;
using SocialService.Application.Feed.GetFeed;
using SocialService.Application.Notifications.GetMyNotifications;
using SocialService.Application.Users.ExportMySocialData;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class ClubMembershipEndpointsTests(SocialServiceApiFactory factory)
{
    private const string ClubsRoute = "/api/social/clubs";

    private readonly Guid _adminId = Guid.CreateVersion7();

    [Fact]
    public async Task Join_AnOpenClub_Returns201AndTwiceIs409()
    {
        (_, ClubDetailResponse club) = await ClubAsync("Open");
        Guid user = await UserAsync();

        HttpResponseMessage first = await JoinAsync(user, club.Id);
        HttpResponseMessage second = await JoinAsync(user, club.Id);

        first.StatusCode.Should().Be(HttpStatusCode.Created);
        (await first.Content.ReadFromJsonAsync<JoinClubResponse>())!.Status.Should().Be("Active");
        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await DetailAsync(user, club.Slug)).MyRole.Should().Be("Member");
    }

    [Fact]
    public async Task Join_ARequestClub_Returns202AndTheOwnerAcceptsIt()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Request");
        Guid user = await UserAsync();

        HttpResponseMessage response = await JoinAsync(user, club.Id);
        PagedResult<ClubRequestResponse> requests = await GetAsync<PagedResult<ClubRequestResponse>>(owner, $"{ClubsRoute}/{club.Id}/requests");
        HttpResponseMessage accepted = await PostAsync(owner, $"{ClubsRoute}/{club.Id}/requests/{user}/accept");

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        requests.Items.Should().ContainSingle(request => request.UserId == user);
        accepted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await DetailAsync(user, club.Slug)).MyRole.Should().Be("Member");
    }

    [Fact]
    public async Task RejectRequest_RemovesIt()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Request");
        Guid user = await UserAsync();
        await JoinAsync(user, club.Id);

        (await PostAsync(owner, $"{ClubsRoute}/{club.Id}/requests/{user}/reject")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await GetAsync<PagedResult<ClubRequestResponse>>(owner, $"{ClubsRoute}/{club.Id}/requests")).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Requests_ForAPlainMember_Are404()
    {
        (_, ClubDetailResponse club) = await ClubAsync("Open");
        Guid member = await MemberAsync(club.Id);
        using HttpClient client = factory.CreateAuthenticatedClient(member);

        (await client.GetAsync($"{ClubsRoute}/{club.Id}/requests")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SwitchingToOpen_AcceptsThePendingRequests()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Request");
        Guid user = await UserAsync();
        await JoinAsync(user, club.Id);
        using HttpClient client = factory.CreateAuthenticatedClient(owner);

        (await client.PutAsJsonAsync($"{ClubsRoute}/{club.Id}", new { name = club.Name, visibility = "Public", joinPolicy = "Open" }))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await DetailAsync(user, club.Slug)).MyRole.Should().Be("Member");
    }

    [Fact]
    public async Task Join_WhenAnAdminBlockedYou_Is403ButYouStillSeeTheClub()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        Guid admin = await MemberAsync(club.Id);
        await ChangeRoleAsync(owner, club.Id, admin, "Admin");
        Guid user = await UserAsync();
        (await BlockAsync(admin, user)).EnsureSuccessStatusCode();

        HttpResponseMessage response = await JoinAsync(user, club.Id);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Club.JoinNotAllowed");
        (await DetailAsync(user, club.Slug)).MyRole.Should().BeNull();
    }

    [Fact]
    public async Task Join_AfterYouBlockedTheOwner_IsAllowedAndYouSeeThemInTheList()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        Guid user = await UserAsync();
        (await BlockAsync(user, owner)).EnsureSuccessStatusCode();

        (await JoinAsync(user, club.Id)).StatusCode.Should().Be(HttpStatusCode.Created);

        (await MembersAsync(user, club.Id)).Items.Should().Contain(member => member.UserId == owner && member.Role == "Owner");
    }

    [Fact]
    public async Task Members_SomeoneWhoBlockedYou_AppearsWithoutIdentity()
    {
        (_, ClubDetailResponse club) = await ClubAsync("Open");
        Guid viewer = await MemberAsync(club.Id);
        Guid blocker = await MemberAsync(club.Id);
        (await BlockAsync(blocker, viewer)).EnsureSuccessStatusCode();

        PagedResult<ClubMemberResponse> members = await MembersAsync(viewer, club.Id);

        members.TotalCount.Should().Be(3);
        members.Items.Should().ContainSingle(member => member.UserId == null);
        members.Items.Should().NotContain(member => member.UserId == blocker);
    }

    [Fact]
    public async Task Members_PrivateProfiles_AreNamedOnlyToOtherMembers()
    {
        (_, ClubDetailResponse club) = await ClubAsync("Open");
        Guid hidden = await MemberAsync(club.Id, ProfileVisibility.Private);
        Guid member = await MemberAsync(club.Id);

        PagedResult<ClubMemberResponse> forOutsider = await MembersAsync(null, club.Id);
        PagedResult<ClubMemberResponse> forMember = await MembersAsync(member, club.Id);

        forOutsider.Items.Should().NotContain(entry => entry.UserId == hidden);
        forMember.Items.Should().Contain(entry => entry.UserId == hidden);
        (await DetailAsync(null, club.Slug)).MemberCount.Should().Be(3);
    }

    [Fact]
    public async Task Members_OfAPrivateClub_Are404ForOutsiders()
    {
        (_, ClubDetailResponse club) = await ClubAsync("Request", "Private");

        (await factory.CreateClient().GetAsync($"{ClubsRoute}/{club.Id}/members")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Leave_AMemberLeavesButTheOwnerCannot()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        Guid member = await MemberAsync(club.Id);

        (await DeleteAsync(member, $"{ClubsRoute}/{club.Id}/members/me")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        HttpResponseMessage ownerLeaving = await DeleteAsync(owner, $"{ClubsRoute}/{club.Id}/members/me");

        ownerLeaving.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ownerLeaving.Content.ReadAsStringAsync()).Should().Contain("Club.OwnerCannotLeave");
    }

    [Fact]
    public async Task Remove_AdminsRemoveMembersButOnlyTheOwnerRemovesAdmins()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        Guid admin = await MemberAsync(club.Id);
        Guid otherAdmin = await MemberAsync(club.Id);
        Guid member = await MemberAsync(club.Id);
        await ChangeRoleAsync(owner, club.Id, admin, "Admin");
        await ChangeRoleAsync(owner, club.Id, otherAdmin, "Admin");

        (await DeleteAsync(admin, $"{ClubsRoute}/{club.Id}/members/{member}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await DeleteAsync(admin, $"{ClubsRoute}/{club.Id}/members/{otherAdmin}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await DeleteAsync(owner, $"{ClubsRoute}/{club.Id}/members/{otherAdmin}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Theory]
    [InlineData("Owner", "Club.RoleInvalid")]
    [InlineData("Boss", "role")]
    public async Task ChangeRole_ToOwnerOrToSomethingUnknown_Is400(string role, string expected)
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        Guid member = await MemberAsync(club.Id);
        using HttpClient client = factory.CreateAuthenticatedClient(owner);

        HttpResponseMessage response = await client.PutAsJsonAsync($"{ClubsRoute}/{club.Id}/members/{member}/role", new { role });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain(expected);
    }

    [Fact]
    public async Task Transfer_AndBackAgain_KeepsExactlyOneOwner()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        Guid successor = await MemberAsync(club.Id);

        (await PostAsync(owner, $"{ClubsRoute}/{club.Id}/transfer", new { userId = successor })).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await DetailAsync(successor, club.Slug)).MyRole.Should().Be("Owner");
        (await DetailAsync(owner, club.Slug)).MyRole.Should().Be("Admin");

        (await PostAsync(successor, $"{ClubsRoute}/{club.Id}/transfer", new { userId = owner })).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await DetailAsync(owner, club.Slug)).MyRole.Should().Be("Owner");
        (await MembersAsync(owner, club.Id)).Items.Count(member => member.Role == "Owner").Should().Be(1);
    }

    [Fact]
    public async Task TheDatabase_RejectsASecondOwner()
    {
        (_, ClubDetailResponse club) = await ClubAsync("Open");
        Guid intruder = Guid.CreateVersion7();

        Func<Task> secondOwner = () => factory.ExecuteSqlAsync(
            "INSERT INTO club_memberships (id, club_id, user_id, role, status, joined_at_utc, created_at_utc, updated_at_utc) " +
            $"VALUES ('{Guid.CreateVersion7()}', '{club.Id}', '{intruder}', 'Owner', 'Active', now(), now(), now())");

        await secondOwner.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task Invitation_IsListedAndAcceptingJoinsARequestClub()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Request");
        Guid user = await UserAsync();

        (await PostAsync(owner, $"{ClubsRoute}/{club.Id}/invitations", new { userId = user })).StatusCode.Should().Be(HttpStatusCode.Created);
        IReadOnlyList<ClubInvitationResponse> invitations = await GetAsync<IReadOnlyList<ClubInvitationResponse>>(user, "/api/social/club-invitations");
        HttpResponseMessage accepted = await PostAsync(user, $"/api/social/club-invitations/{club.Id}/accept");

        invitations.Should().ContainSingle(invitation => invitation.Club.Id == club.Id);
        accepted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await DetailAsync(user, club.Slug)).MyRole.Should().Be("Member");
    }

    [Fact]
    public async Task Invitation_CanBeDeclined()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Request");
        Guid user = await UserAsync();
        await PostAsync(owner, $"{ClubsRoute}/{club.Id}/invitations", new { userId = user });

        (await PostAsync(user, $"/api/social/club-invitations/{club.Id}/decline")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await GetAsync<IReadOnlyList<ClubInvitationResponse>>(user, "/api/social/club-invitations")).Should().BeEmpty();
        (await PostAsync(user, $"/api/social/club-invitations/{club.Id}/accept")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Invitation_ToSomeoneWithABlockOrAlreadyInside_Fails()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        Guid blocked = await UserAsync();
        Guid member = await MemberAsync(club.Id);
        (await BlockAsync(blocked, owner)).EnsureSuccessStatusCode();

        (await PostAsync(owner, $"{ClubsRoute}/{club.Id}/invitations", new { userId = blocked })).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await PostAsync(owner, $"{ClubsRoute}/{club.Id}/invitations", new { userId = member })).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Mine_ListsMyClubsWithRoleAndMyPendingRequests()
    {
        Guid me = await UserAsync();
        (_, ClubDetailResponse open) = await ClubAsync("Open");
        (_, ClubDetailResponse request) = await ClubAsync("Request");
        await JoinAsync(me, open.Id);
        await JoinAsync(me, request.Id);
        ClubDetailResponse mine = await CreatedAsync(me, "Request");

        MyClubsResponse clubs = await GetAsync<MyClubsResponse>(me, $"{ClubsRoute}/mine");

        clubs.Memberships.Select(entry => (entry.Club.Id, entry.Role)).Should().BeEquivalentTo([(open.Id, "Member"), (mine.Id, "Owner")]);
        clubs.PendingRequests.Should().ContainSingle(card => card.Id == request.Id);
    }

    [Fact]
    public async Task Mine_WithoutToken_Is401()
    {
        (await factory.CreateClient().GetAsync($"{ClubsRoute}/mine")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UserDeleted_TheOwnerIsSucceededByTheOldestAdmin()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        Guid member = await MemberAsync(club.Id);
        Guid admin = await MemberAsync(club.Id);
        await ChangeRoleAsync(owner, club.Id, admin, "Admin");

        await DeleteUserAsync(owner);

        (await WaitForRoleAsync(admin, club.Slug, "Owner")).Should().BeTrue();
        (await DetailAsync(member, club.Slug)).MyRole.Should().Be("Member");
    }

    [Fact]
    public async Task UserDeleted_TheLastMember_TakesTheClubWithThem()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");

        await DeleteUserAsync(owner);

        bool gone = false;

        for (int attempt = 0; attempt < 40 && !gone; attempt++)
        {
            gone = (await factory.CreateClient().GetAsync($"{ClubsRoute}/{club.Slug}")).StatusCode == HttpStatusCode.NotFound;
            await Task.Delay(250);
        }

        gone.Should().BeTrue();
    }

    [Fact]
    public async Task Report_AndHide_TheClubIsGoneForMembersButNotForItsOwner()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        Guid member = await MemberAsync(club.Id);

        HttpResponseMessage filed = await PostAsync(member, "/api/social/reports", new { targetType = "Club", targetId = club.Id, reason = "HateSpeech" });
        using HttpClient admin = factory.CreateAdminClient(_adminId);
        (await admin.PostAsJsonAsync("/api/admin/social/moderation/hide", new
        {
            targetType = "Club",
            targetId = club.Id,
            reason = "HateSpeech",
            statement = "El nombre del club incita al odio."
        })).EnsureSuccessStatusCode();

        filed.StatusCode.Should().Be(HttpStatusCode.Accepted);
        using HttpClient memberClient = factory.CreateAuthenticatedClient(member);
        (await memberClient.GetAsync($"{ClubsRoute}/{club.Slug}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await DetailAsync(owner, club.Slug)).IsHidden.Should().BeTrue();
        (await GetAsync<CursorPage<NotificationResponse>>(owner, "/api/social/notifications")).Items
            .Should().Contain(notification => notification.Payload.GetProperty("targetType").GetString() == "Club");
    }

    [Fact]
    public async Task Export_ListsMyMemberships()
    {
        (_, ClubDetailResponse club) = await ClubAsync("Open");
        Guid member = await MemberAsync(club.Id);

        SocialExportResponse export = await GetAsync<SocialExportResponse>(member, "/api/social/me/export");

        export.ClubMemberships.Should().ContainSingle(entry => entry.ClubId == club.Id && entry.Role == "Member" && entry.Status == "Active");
    }

    private static string Token() => Guid.NewGuid().ToString("N")[..8];

    private async Task<Guid> UserAsync(ProfileVisibility visibility = ProfileVisibility.Public)
    {
        Guid user = Guid.CreateVersion7();
        await factory.SeedProfileAsync(user, visibility);

        return user;
    }

    private async Task<ClubDetailResponse> CreatedAsync(Guid owner, string joinPolicy, string visibility = "Public")
    {
        using HttpClient client = factory.CreateAuthenticatedClient(owner);
        HttpResponseMessage response = await client.PostAsJsonAsync(ClubsRoute, new { name = $"Club {Token()}", visibility, joinPolicy });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<ClubDetailResponse>())!;
    }

    private async Task<(Guid Owner, ClubDetailResponse Club)> ClubAsync(string joinPolicy, string visibility = "Public")
    {
        Guid owner = await UserAsync();

        return (owner, await CreatedAsync(owner, joinPolicy, visibility));
    }

    private async Task<Guid> MemberAsync(Guid clubId, ProfileVisibility visibility = ProfileVisibility.Public)
    {
        Guid user = await UserAsync(visibility);
        (await JoinAsync(user, clubId)).EnsureSuccessStatusCode();

        return user;
    }

    private async Task<HttpResponseMessage> JoinAsync(Guid user, Guid clubId) => await PostAsync(user, $"{ClubsRoute}/{clubId}/members");

    private async Task ChangeRoleAsync(Guid owner, Guid clubId, Guid user, string role)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(owner);
        (await client.PutAsJsonAsync($"{ClubsRoute}/{clubId}/members/{user}/role", new { role })).EnsureSuccessStatusCode();
    }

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

    private async Task<T> GetAsync<T>(Guid user, string path)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        return (await client.GetFromJsonAsync<T>(path))!;
    }

    private async Task<ClubDetailResponse> DetailAsync(Guid? user, string slug)
    {
        using HttpClient client = user is Guid id ? factory.CreateAuthenticatedClient(id) : factory.CreateClient();

        return (await client.GetFromJsonAsync<ClubDetailResponse>($"{ClubsRoute}/{slug}"))!;
    }

    private async Task<PagedResult<ClubMemberResponse>> MembersAsync(Guid? user, Guid clubId)
    {
        using HttpClient client = user is Guid id ? factory.CreateAuthenticatedClient(id) : factory.CreateClient();

        return (await client.GetFromJsonAsync<PagedResult<ClubMemberResponse>>($"{ClubsRoute}/{clubId}/members"))!;
    }

    private Task DeleteUserAsync(Guid userId) =>
        factory.PublishUserDeletedAsync(new UserDeleted { MessageId = Guid.CreateVersion7(), UserId = userId, OccurredAtUtc = DateTime.UtcNow });

    private async Task<bool> WaitForRoleAsync(Guid user, string slug, string role)
    {
        for (int attempt = 0; attempt < 40; attempt++)
        {
            if ((await DetailAsync(user, slug)).MyRole == role)
            {
                return true;
            }

            await Task.Delay(250);
        }

        return false;
    }
}
