using System.Net;
using System.Net.Http.Json;
using Common.Contracts.Users;
using FluentAssertions;
using SocialService.Application.Clubs;
using SocialService.Application.Comments;
using SocialService.Application.Feed.GetFeed;
using SocialService.Application.Notifications.GetMyNotifications;
using SocialService.Application.Notifications.GetUnreadNotificationCount;
using SocialService.Application.Notifications.PurgeExpiredNotifications;
using SocialService.Domain.Notifications;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class NotificationEndpointsTests(SocialServiceApiFactory factory)
{
    private const string Route = "/api/social/notifications";
    private static readonly DateTime Base = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Follow_APublicProfile_NotifiesNewFollowerAndUnfollowingWithdrawsIt()
    {
        Guid me = await UserAsync();
        Guid follower = await UserAsync();

        await FollowAsync(follower, me);

        (await TypesAsync(me)).Should().Equal("NewFollower");
        (await ListAsync(me)).Items.Single().ActorId.Should().Be(follower);

        (await DeleteAsync(follower, $"/api/social/follows/{me}")).EnsureSuccessStatusCode();

        (await TypesAsync(me)).Should().BeEmpty();
    }

    [Fact]
    public async Task Follow_APrivateProfile_NotifiesTheRequestAndAcceptingNotifiesBack()
    {
        Guid me = await UserAsync(ProfileVisibility.Private);
        Guid requester = await UserAsync();

        await FollowAsync(requester, me);
        (await TypesAsync(me)).Should().Equal("FollowRequested");

        (await PostAsync(me, $"/api/social/follow-requests/{requester}/accept")).EnsureSuccessStatusCode();

        (await TypesAsync(me)).Should().BeEmpty();
        (await TypesAsync(requester)).Should().Equal("FollowAccepted");
    }

    [Fact]
    public async Task Follow_AgainAfterTheProfileTurnsPrivate_DoesNotReviveTheOldNewFollower()
    {
        Guid me = await UserAsync();
        Guid follower = await UserAsync();
        await FollowAsync(follower, me);
        (await DeleteAsync(follower, $"/api/social/follows/{me}")).EnsureSuccessStatusCode();
        await factory.PublishAsync(FeedEvents.ProfileBecomes(me, "Private"));
        await factory.WaitForProfileVisibilityAsync(me, ProfileVisibility.Private);

        await FollowAsync(follower, me);
        (await PostAsync(me, $"/api/social/follow-requests/{follower}/accept")).EnsureSuccessStatusCode();

        (await TypesAsync(me)).Should().BeEmpty();
        (await factory.CountNotificationsAsync(me)).Should().Be(1);
    }

    [Fact]
    public async Task FollowRequest_RejectedOrWithdrawn_Disappears()
    {
        Guid me = await UserAsync(ProfileVisibility.Private);
        Guid rejected = await UserAsync();
        Guid withdrawn = await UserAsync();
        await FollowAsync(rejected, me);
        await FollowAsync(withdrawn, me);

        (await PostAsync(me, $"/api/social/follow-requests/{rejected}/reject")).EnsureSuccessStatusCode();
        (await DeleteAsync(withdrawn, $"/api/social/follows/{me}")).EnsureSuccessStatusCode();

        (await TypesAsync(me)).Should().BeEmpty();
    }

    [Fact]
    public async Task Kudo_NotifiesTheOwnerWithThePeakAndRemovingItWithdrawsIt()
    {
        Guid owner = await UserAsync();
        Guid giver = await UserAsync();
        Guid ascent = await RegisterAsync(owner, "Public");

        await PutAsync(giver, $"/api/social/ascents/{ascent}/kudos");
        await PutAsync(giver, $"/api/social/ascents/{ascent}/kudos");

        NotificationResponse notification = (await ListAsync(owner)).Items.Should().ContainSingle().Subject;
        notification.Should().BeEquivalentTo(new { Type = "KudoReceived", SubjectType = "Ascent", SubjectId = ascent, ActorId = (Guid?)giver });
        notification.Payload.GetProperty("peakName").GetString().Should().Be("Aneto");

        (await DeleteAsync(giver, $"/api/social/ascents/{ascent}/kudos")).EnsureSuccessStatusCode();

        (await TypesAsync(owner)).Should().BeEmpty();
    }

    [Fact]
    public async Task Kudo_RegivenAfterRemoving_LeavesASingleNotification()
    {
        Guid owner = await UserAsync();
        Guid giver = await UserAsync();
        Guid ascent = await RegisterAsync(owner, "Public");

        await PutAsync(giver, $"/api/social/ascents/{ascent}/kudos");
        (await DeleteAsync(giver, $"/api/social/ascents/{ascent}/kudos")).EnsureSuccessStatusCode();
        await PutAsync(giver, $"/api/social/ascents/{ascent}/kudos");

        (await TypesAsync(owner)).Should().Equal("KudoReceived");
        (await factory.CountNotificationsAsync(owner)).Should().Be(1);
    }

    [Fact]
    public async Task Kudo_OnAnAscentThatTurnsPrivate_Disappears()
    {
        Guid owner = await UserAsync();
        Guid giver = await UserAsync();
        Guid ascent = await RegisterAsync(owner, "Public");
        await PutAsync(giver, $"/api/social/ascents/{ascent}/kudos");

        await factory.PublishAsync(FeedEvents.Updated(ascent, owner, "Private", Base.AddMinutes(5)));
        await factory.WaitForFeedAscentAsync(ascent, feedAscent => feedAscent.LastEventAtUtc == Base.AddMinutes(5));

        (await TypesAsync(owner)).Should().BeEmpty();
    }

    [Fact]
    public async Task Comment_NotifiesTheOwnerButNotWhenTheOwnerComments()
    {
        Guid owner = await UserAsync();
        Guid writer = await UserAsync();
        Guid ascent = await RegisterAsync(owner, "Public");

        CommentResponse comment = await CommentAsync(writer, ascent);
        await CommentAsync(owner, ascent);

        NotificationResponse notification = (await ListAsync(owner)).Items.Should().ContainSingle().Subject;
        notification.Should().BeEquivalentTo(new { Type = "CommentReceived", SubjectType = "Comment", SubjectId = comment.Id });
        notification.Payload.GetProperty("ascentId").GetGuid().Should().Be(ascent);
    }

    [Fact]
    public async Task Comment_DeletedOrHidden_Disappears()
    {
        Guid owner = await UserAsync();
        Guid writer = await UserAsync();
        Guid ascent = await RegisterAsync(owner, "Public");
        CommentResponse deleted = await CommentAsync(writer, ascent);
        CommentResponse hidden = await CommentAsync(writer, ascent);

        (await DeleteAsync(writer, $"/api/social/comments/{deleted.Id}")).EnsureSuccessStatusCode();
        await factory.ExecuteSqlAsync($"UPDATE comments SET moderation_status = 'Hidden' WHERE id = '{hidden.Id}'");

        (await TypesAsync(owner)).Should().BeEmpty();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Block_InEitherDirection_HidesTheNotificationsBetweenThem(bool recipientBlocks)
    {
        Guid me = await UserAsync();
        Guid other = await UserAsync();
        Guid ascent = await RegisterAsync(me, "Public");
        await CommentAsync(other, ascent);

        (await PostAsync(recipientBlocks ? me : other, "/api/social/blocks", new { userId = recipientBlocks ? other : me })).EnsureSuccessStatusCode();

        (await TypesAsync(me)).Should().BeEmpty();
        (await UnreadAsync(me)).Should().Be(0);
    }

    [Fact]
    public async Task JoinRequest_NotifiesOwnerAndAdminsAndDisappearsForAllOnceResolved()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Request");
        Guid admin = await UserAsync();
        Guid requester = await UserAsync();
        await InviteAndAcceptAsync(owner, club.Id, admin);
        using (HttpClient client = factory.CreateAuthenticatedClient(owner))
        {
            (await client.PutAsJsonAsync($"/api/social/clubs/{club.Id}/members/{admin}/role", new { role = "Admin" })).EnsureSuccessStatusCode();
        }

        (await PostAsync(requester, $"/api/social/clubs/{club.Id}/members")).StatusCode.Should().Be(HttpStatusCode.Accepted);

        NotificationResponse forOwner = (await ListAsync(owner)).Items.Single(item => item.Type == "ClubJoinRequested");
        forOwner.Payload.GetProperty("clubSlug").GetString().Should().Be(club.Slug);
        (await TypesAsync(admin)).Should().Contain("ClubJoinRequested");

        (await PostAsync(admin, $"/api/social/clubs/{club.Id}/requests/{requester}/accept")).EnsureSuccessStatusCode();

        (await TypesAsync(owner)).Should().NotContain("ClubJoinRequested");
        (await TypesAsync(admin)).Should().NotContain("ClubJoinRequested");
    }

    [Fact]
    public async Task Invitation_NotifiesTheInviteeAndDecliningWithdrawsIt()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync("Open");
        Guid invitee = await UserAsync();

        (await PostAsync(owner, $"/api/social/clubs/{club.Id}/invitations", new { userId = invitee })).EnsureSuccessStatusCode();

        NotificationResponse notification = (await ListAsync(invitee)).Items.Should().ContainSingle().Subject;
        notification.Should().BeEquivalentTo(new { Type = "ClubInvitation", SubjectId = club.Id, ActorId = (Guid?)owner });

        (await PostAsync(invitee, $"/api/social/club-invitations/{club.Id}/decline")).EnsureSuccessStatusCode();

        (await TypesAsync(invitee)).Should().BeEmpty();
    }

    [Fact]
    public async Task UnreadCount_MatchesTheVisibleListAndMarkingUpdatesIt()
    {
        Guid me = await UserAsync();
        Guid first = await UserAsync();
        Guid second = await UserAsync();
        Guid third = await UserAsync();
        await FollowAsync(first, me);
        await FollowAsync(second, me);
        await FollowAsync(third, me);
        (await DeleteAsync(third, $"/api/social/follows/{me}")).EnsureSuccessStatusCode();
        CursorPage<NotificationResponse> page = await ListAsync(me);

        (await UnreadAsync(me)).Should().Be(2);

        (await PostAsync(me, $"{Route}/{page.Items[^1].Id}/read")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await UnreadAsync(me)).Should().Be(1);
        (await ListAsync(me)).Items[^1].ReadAtUtc.Should().NotBeNull();

        (await PostAsync(me, $"{Route}/read", new { upTo = page.Items[0].Id })).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await UnreadAsync(me)).Should().Be(0);
    }

    [Fact]
    public async Task MarkOne_SomeoneElses_IsNotFound()
    {
        Guid me = await UserAsync();
        Guid follower = await UserAsync();
        Guid intruder = await UserAsync();
        await FollowAsync(follower, me);
        Guid notificationId = (await ListAsync(me)).Items.Single().Id;

        (await PostAsync(intruder, $"{Route}/{notificationId}/read")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await PostAsync(me, $"{Route}/{Guid.CreateVersion7()}/read")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await UnreadAsync(me)).Should().Be(1);
    }

    [Fact]
    public async Task MarkUpTo_WithoutACursor_Returns400()
    {
        Guid me = await UserAsync();

        (await PostAsync(me, $"{Route}/read", new { upTo = Guid.Empty })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UserDeleted_RemovesTheNotificationsTheyCaused()
    {
        Guid me = await UserAsync();
        Guid follower = await UserAsync();
        await FollowAsync(follower, me);

        await factory.PublishUserDeletedAsync(new UserDeleted { MessageId = Guid.CreateVersion7(), UserId = follower, OccurredAtUtc = DateTime.UtcNow });
        await factory.WaitForTombstoneAsync(follower);

        (await factory.CountNotificationsAsync(me)).Should().Be(0);
    }

    [Fact]
    public async Task Purge_DeletesByTheThreeRetentionPeriods()
    {
        Guid me = await UserAsync();
        DateTime now = DateTime.UtcNow;
        await InsertAsync(me, "NewFollower", now.AddDays(-100), readAt: now.AddDays(-95));
        await InsertAsync(me, "NewFollower", now.AddDays(-100), readAt: null);
        await InsertAsync(me, "NewFollower", now.AddDays(-400), readAt: null);
        await InsertAsync(me, "ModerationDecision", now.AddDays(-400), readAt: now.AddDays(-399));
        await InsertAsync(me, "ModerationDecision", now.AddDays(-800), readAt: null);

        await factory.SendAsync(new PurgeExpiredNotificationsCommand(
            new NotificationPurge(now.AddDays(-90), now.AddDays(-365), now.AddDays(-730))));

        (await factory.CountNotificationsAsync(me)).Should().Be(2);
    }

    private async Task<Guid> UserAsync(ProfileVisibility visibility = ProfileVisibility.Public)
    {
        Guid user = Guid.CreateVersion7();
        await factory.SeedProfileAsync(user, visibility);

        return user;
    }

    private async Task<Guid> RegisterAsync(Guid userId, string visibility)
    {
        Guid ascentId = Guid.CreateVersion7();
        await factory.PublishAsync(FeedEvents.Registered(ascentId, userId, visibility, Base));
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.RegisteredAtUtc is not null);

        return ascentId;
    }

    private async Task<(Guid Owner, ClubDetailResponse Club)> ClubAsync(string joinPolicy)
    {
        Guid owner = await UserAsync();
        HttpResponseMessage response = await PostAsync(owner, "/api/social/clubs", new
        {
            name = $"Club {Guid.NewGuid().ToString("N")[..8]}",
            visibility = "Public",
            joinPolicy
        });
        response.EnsureSuccessStatusCode();

        return (owner, (await response.Content.ReadFromJsonAsync<ClubDetailResponse>())!);
    }

    private async Task InviteAndAcceptAsync(Guid owner, Guid clubId, Guid user)
    {
        (await PostAsync(owner, $"/api/social/clubs/{clubId}/invitations", new { userId = user })).EnsureSuccessStatusCode();
        (await PostAsync(user, $"/api/social/club-invitations/{clubId}/accept")).EnsureSuccessStatusCode();
    }

    private async Task FollowAsync(Guid follower, Guid followee) =>
        (await PostAsync(follower, "/api/social/follows", new { userId = followee })).EnsureSuccessStatusCode();

    private async Task<CommentResponse> CommentAsync(Guid author, Guid ascentId)
    {
        HttpResponseMessage response = await PostAsync(author, $"/api/social/ascents/{ascentId}/comments", new { body = "¡Qué día!" });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<CommentResponse>())!;
    }

    private Task InsertAsync(Guid recipient, string type, DateTime createdAt, DateTime? readAt) =>
        factory.ExecuteSqlAsync(
            "INSERT INTO notifications (id, recipient_id, type, actor_id, subject_type, subject_id, payload, read_at_utc, created_at_utc, updated_at_utc) "
            + $"VALUES ('{Guid.CreateVersion7()}', '{recipient}', '{type}', NULL, 'User', '{Guid.CreateVersion7()}', '{{{{}}}}', "
            + $"{(readAt is null ? "NULL" : $"'{readAt:O}'")}, '{createdAt:O}', '{createdAt:O}')");

    private async Task<HttpResponseMessage> PostAsync(Guid user, string path, object? body = null)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        return body is null ? await client.PostAsync(path, null) : await client.PostAsJsonAsync(path, body);
    }

    private async Task PutAsync(Guid user, string path)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);
        (await client.PutAsync(path, null)).EnsureSuccessStatusCode();
    }

    private async Task<HttpResponseMessage> DeleteAsync(Guid user, string path)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        return await client.DeleteAsync(path);
    }

    private async Task<CursorPage<NotificationResponse>> ListAsync(Guid user)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        return (await client.GetFromJsonAsync<CursorPage<NotificationResponse>>($"{Route}?size=50"))!;
    }

    private async Task<IReadOnlyList<string>> TypesAsync(Guid user) => [.. (await ListAsync(user)).Items.Select(item => item.Type)];

    private async Task<int> UnreadAsync(Guid user)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        return (await client.GetFromJsonAsync<UnreadNotificationCountResponse>($"{Route}/unread-count"))!.Count;
    }
}
