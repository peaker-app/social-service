using System.Net;
using System.Net.Http.Json;
using Common.API.Responses;
using FluentAssertions;
using SocialService.Application.Follows.FollowUser;
using SocialService.Application.Follows.GetRelationship;
using SocialService.Application.Follows.GetRelationshipSummary;
using SocialService.Application.Follows.ListFollowers;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class FollowEndpointsTests(SocialServiceApiFactory factory)
{
    [Fact]
    public async Task Follow_APublicProfile_Returns201AndFollows()
    {
        (Guid me, Guid target) = await PairAsync(ProfileVisibility.Public);

        using HttpResponseMessage response = await FollowAsync(me, target);
        FollowResultResponse? result = await response.Content.ReadFromJsonAsync<FollowResultResponse>();

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        result!.Status.Should().Be(FollowResultResponse.Following);
    }

    [Fact]
    public async Task Follow_APrivateProfile_Returns202AndLeavesARequest()
    {
        (Guid me, Guid target) = await PairAsync(ProfileVisibility.Private);

        using HttpResponseMessage response = await FollowAsync(me, target);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await factory.ReadFollowStatusAsync(me, target)).Should().Be(FollowStatus.Pending);
    }

    [Fact]
    public async Task Follow_AnUnknownProfile_Returns404()
    {
        using HttpResponseMessage response = await FollowAsync(Guid.CreateVersion7(), Guid.CreateVersion7());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Follow_Yourself_Returns400()
    {
        Guid me = Guid.CreateVersion7();
        await factory.SeedProfileAsync(me, ProfileVisibility.Public);

        using HttpResponseMessage response = await FollowAsync(me, me);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Follow_Twice_Returns409()
    {
        (Guid me, Guid target) = await PairAsync(ProfileVisibility.Public);
        (await FollowAsync(me, target)).EnsureSuccessStatusCode();

        using HttpResponseMessage response = await FollowAsync(me, target);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Follow_WithoutAToken_Returns401()
    {
        using HttpClient anonymous = factory.CreateClient();

        using HttpResponseMessage response =
            await anonymous.PostAsJsonAsync("/api/social/follows", new { userId = Guid.CreateVersion7() });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Follow_TwoRequestsInFlight_LeaveASingleRowAndOneConflict()
    {
        (Guid me, Guid target) = await PairAsync(ProfileVisibility.Public);

        HttpResponseMessage[] responses = await Task.WhenAll(FollowAsync(me, target), FollowAsync(me, target));

        responses.Select(response => response.StatusCode).Should()
            .BeEquivalentTo([HttpStatusCode.Created, HttpStatusCode.Conflict]);
        (await factory.CountFollowsAsync(me, target)).Should().Be(1);
    }

    [Fact]
    public async Task Unfollow_AnExistingFollow_Returns204AndRemovesIt()
    {
        (Guid me, Guid target) = await PairAsync(ProfileVisibility.Public);
        (await FollowAsync(me, target)).EnsureSuccessStatusCode();
        using HttpClient client = factory.CreateAuthenticatedClient(me);

        using HttpResponseMessage response = await client.DeleteAsync(new Uri($"/api/social/follows/{target}", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await factory.CountFollowsAsync(me, target)).Should().Be(0);
    }

    [Fact]
    public async Task Unfollow_WithoutARelation_Returns404()
    {
        using HttpClient client = factory.CreateAuthenticatedClient(Guid.CreateVersion7());

        using HttpResponseMessage response =
            await client.DeleteAsync(new Uri($"/api/social/follows/{Guid.CreateVersion7()}", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Follow_APublicProfile_PublishesFollowAccepted()
    {
        (Guid me, Guid target) = await PairAsync(ProfileVisibility.Public);

        (await FollowAsync(me, target)).EnsureSuccessStatusCode();

        (await factory.WaitForPublishedFollowAcceptedAsync(me, target)).Should().BeTrue();
    }

    [Fact]
    public async Task Follow_APrivateProfile_PublishesNothingUntilAccepted()
    {
        (Guid requester, Guid owner) = await PairAsync(ProfileVisibility.Private);

        (await FollowAsync(requester, owner)).EnsureSuccessStatusCode();

        (await factory.CountFollowAcceptedOutboxMessagesAsync(requester, owner)).Should().Be(0);
    }

    [Fact]
    public async Task AcceptRequest_PublishesFollowAccepted()
    {
        (Guid requester, Guid owner) = await PairAsync(ProfileVisibility.Private);
        (await FollowAsync(requester, owner)).EnsureSuccessStatusCode();
        using HttpClient ownerClient = factory.CreateAuthenticatedClient(owner);

        (await ownerClient.PostAsync(
            new Uri($"/api/social/follow-requests/{requester}/accept", UriKind.Relative), null))
            .EnsureSuccessStatusCode();

        (await factory.WaitForPublishedFollowAcceptedAsync(requester, owner)).Should().BeTrue();
    }

    [Fact]
    public async Task AcceptRequest_TurnsTheRequestIntoAFollow()
    {
        (Guid requester, Guid owner) = await PairAsync(ProfileVisibility.Private);
        (await FollowAsync(requester, owner)).EnsureSuccessStatusCode();
        using HttpClient ownerClient = factory.CreateAuthenticatedClient(owner);

        using HttpResponseMessage response = await ownerClient.PostAsync(
            new Uri($"/api/social/follow-requests/{requester}/accept", UriKind.Relative), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await factory.ReadFollowStatusAsync(requester, owner)).Should().Be(FollowStatus.Accepted);
    }

    [Fact]
    public async Task RejectRequest_RemovesTheRequest()
    {
        (Guid requester, Guid owner) = await PairAsync(ProfileVisibility.Private);
        (await FollowAsync(requester, owner)).EnsureSuccessStatusCode();
        using HttpClient ownerClient = factory.CreateAuthenticatedClient(owner);

        using HttpResponseMessage response = await ownerClient.PostAsync(
            new Uri($"/api/social/follow-requests/{requester}/reject", UriKind.Relative), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await factory.CountFollowsAsync(requester, owner)).Should().Be(0);
    }

    [Fact]
    public async Task AcceptRequest_WhenThereIsNone_Returns404()
    {
        using HttpClient client = factory.CreateAuthenticatedClient(Guid.CreateVersion7());

        using HttpResponseMessage response = await client.PostAsync(
            new Uri($"/api/social/follow-requests/{Guid.CreateVersion7()}/accept", UriKind.Relative), null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ListRequests_ShowsIncomingAndSentRequests()
    {
        (Guid requester, Guid owner) = await PairAsync(ProfileVisibility.Private);
        (await FollowAsync(requester, owner)).EnsureSuccessStatusCode();

        PagedResponse<FollowListItemResponse>? incoming = await factory.CreateAuthenticatedClient(owner)
            .GetFromJsonAsync<PagedResponse<FollowListItemResponse>>(new Uri("/api/social/follow-requests", UriKind.Relative));
        PagedResponse<FollowListItemResponse>? sent = await factory.CreateAuthenticatedClient(requester)
            .GetFromJsonAsync<PagedResponse<FollowListItemResponse>>(new Uri("/api/social/follow-requests/sent", UriKind.Relative));

        incoming!.Items.Should().ContainSingle(item => item.UserId == requester);
        sent!.Items.Should().ContainSingle(item => item.UserId == owner);
    }

    [Fact]
    public async Task RemoveFollower_CutsTheRelationFromTheFollowedSide()
    {
        (Guid follower, Guid owner) = await PairAsync(ProfileVisibility.Public);
        (await FollowAsync(follower, owner)).EnsureSuccessStatusCode();
        using HttpClient ownerClient = factory.CreateAuthenticatedClient(owner);

        using HttpResponseMessage response =
            await ownerClient.DeleteAsync(new Uri($"/api/social/followers/{follower}", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await factory.CountFollowsAsync(follower, owner)).Should().Be(0);
    }

    [Fact]
    public async Task ListFollowers_OfAPublicProfile_IsOpenToAnonymous()
    {
        (Guid follower, Guid owner) = await PairAsync(ProfileVisibility.Public);
        (await FollowAsync(follower, owner)).EnsureSuccessStatusCode();
        using HttpClient anonymous = factory.CreateClient();

        PagedResponse<FollowListItemResponse>? followers = await anonymous
            .GetFromJsonAsync<PagedResponse<FollowListItemResponse>>(new Uri($"/api/social/users/{owner}/followers", UriKind.Relative));

        followers!.Items.Should().ContainSingle(item => item.UserId == follower);
    }

    [Fact]
    public async Task ListFollowing_OfAPrivateProfile_Returns404ToANonFollower()
    {
        (Guid stranger, Guid owner) = await PairAsync(ProfileVisibility.Private);
        using HttpClient client = factory.CreateAuthenticatedClient(stranger);

        using HttpResponseMessage response =
            await client.GetAsync(new Uri($"/api/social/users/{owner}/following", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ListFollowers_OfAPrivateProfile_IsOpenToAnAcceptedFollower()
    {
        (Guid follower, Guid owner) = await AcceptedFollowOfPrivateProfileAsync();
        using HttpClient client = factory.CreateAuthenticatedClient(follower);

        using HttpResponseMessage response =
            await client.GetAsync(new Uri($"/api/social/users/{owner}/followers", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Summary_CountsAndReportsTheRelationOfTheRequester()
    {
        (Guid me, Guid target) = await PairAsync(ProfileVisibility.Private);
        (await FollowAsync(me, target)).EnsureSuccessStatusCode();

        RelationshipSummaryResponse? summary = await factory.CreateAuthenticatedClient(me)
            .GetFromJsonAsync<RelationshipSummaryResponse>(new Uri($"/api/social/users/{target}/summary", UriKind.Relative));

        summary.Should().Be(new RelationshipSummaryResponse(target, 0, 0, nameof(Relationship.Requested)));
    }

    [Fact]
    public async Task Summary_ForAnonymous_HasNoRelation()
    {
        Guid target = Guid.CreateVersion7();
        await factory.SeedProfileAsync(target, ProfileVisibility.Private);

        RelationshipSummaryResponse? summary = await factory.CreateClient()
            .GetFromJsonAsync<RelationshipSummaryResponse>(new Uri($"/api/social/users/{target}/summary", UriKind.Relative));

        summary!.Relationship.Should().BeNull();
    }

    [Fact]
    public async Task InternalRelationship_ReportsAnAcceptedFollow()
    {
        (Guid follower, Guid owner) = await AcceptedFollowOfPrivateProfileAsync();

        RelationshipResponse? relationship = await factory.CreateClient()
            .GetFromJsonAsync<RelationshipResponse>(new Uri($"/internal/relationships/{follower}/{owner}", UriKind.Relative));

        relationship.Should().Be(new RelationshipResponse(owner, Follows: true, Blocked: false, BlockedByViewer: false));
    }

    [Fact]
    public async Task InternalRelationship_DoesNotCountAPendingRequestAsFollowing()
    {
        (Guid requester, Guid owner) = await PairAsync(ProfileVisibility.Private);
        (await FollowAsync(requester, owner)).EnsureSuccessStatusCode();

        RelationshipResponse? relationship = await factory.CreateClient()
            .GetFromJsonAsync<RelationshipResponse>(new Uri($"/internal/relationships/{requester}/{owner}", UriKind.Relative));

        relationship!.Follows.Should().BeFalse();
    }

    private async Task<(Guid Me, Guid Target)> PairAsync(ProfileVisibility targetVisibility)
    {
        Guid me = Guid.CreateVersion7();
        Guid target = Guid.CreateVersion7();
        await factory.SeedProfileAsync(me, ProfileVisibility.Public);
        await factory.SeedProfileAsync(target, targetVisibility);

        return (me, target);
    }

    private async Task<(Guid Follower, Guid Owner)> AcceptedFollowOfPrivateProfileAsync()
    {
        (Guid follower, Guid owner) = await PairAsync(ProfileVisibility.Private);
        (await FollowAsync(follower, owner)).EnsureSuccessStatusCode();
        (await factory.CreateAuthenticatedClient(owner).PostAsync(
            new Uri($"/api/social/follow-requests/{follower}/accept", UriKind.Relative), null)).EnsureSuccessStatusCode();

        return (follower, owner);
    }

    private async Task<HttpResponseMessage> FollowAsync(Guid followerId, Guid followeeId)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(followerId);

        return await client.PostAsJsonAsync("/api/social/follows", new { userId = followeeId });
    }
}
