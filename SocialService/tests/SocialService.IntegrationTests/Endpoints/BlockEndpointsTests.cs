using System.Net;
using System.Net.Http.Json;
using Common.API.Responses;
using FluentAssertions;
using SocialService.Application.Blocks.BlockUser;
using SocialService.Application.Blocks.ListBlocks;
using SocialService.Application.Follows.GetRelationship;
using SocialService.Application.Follows.ListFollowers;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class BlockEndpointsTests(SocialServiceApiFactory factory)
{
    [Fact]
    public async Task Block_AKnownProfile_Returns201()
    {
        (Guid me, Guid other) = await PairAsync();

        using HttpResponseMessage response = await BlockAsync(me, other);
        BlockResponse? block = await response.Content.ReadFromJsonAsync<BlockResponse>();

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        block!.UserId.Should().Be(other);
        (await factory.CountBlocksAsync(me, other)).Should().Be(1);
    }

    [Fact]
    public async Task Block_RemovesTheFollowsInBothDirections()
    {
        (Guid me, Guid other) = await PairAsync();
        (await FollowAsync(me, other)).EnsureSuccessStatusCode();
        (await FollowAsync(other, me)).EnsureSuccessStatusCode();

        (await BlockAsync(me, other)).EnsureSuccessStatusCode();

        int remaining = await factory.CountFollowsAsync(me, other) + await factory.CountFollowsAsync(other, me);
        remaining.Should().Be(0);
    }

    [Fact]
    public async Task Block_Yourself_Returns400()
    {
        Guid me = Guid.CreateVersion7();
        await factory.SeedProfileAsync(me, ProfileVisibility.Public);

        using HttpResponseMessage response = await BlockAsync(me, me);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Block_AnUnknownProfile_Returns404()
    {
        using HttpResponseMessage response = await BlockAsync(Guid.CreateVersion7(), Guid.CreateVersion7());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Block_Twice_Returns409()
    {
        (Guid me, Guid other) = await PairAsync();
        (await BlockAsync(me, other)).EnsureSuccessStatusCode();

        using HttpResponseMessage response = await BlockAsync(me, other);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Block_TwoRequestsInFlight_LeaveASingleRowAndOneConflict()
    {
        (Guid me, Guid other) = await PairAsync();

        HttpResponseMessage[] responses = await Task.WhenAll(BlockAsync(me, other), BlockAsync(me, other));

        responses.Select(response => response.StatusCode).Should()
            .BeEquivalentTo([HttpStatusCode.Created, HttpStatusCode.Conflict]);
        (await factory.CountBlocksAsync(me, other)).Should().Be(1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Follow_WithABlockInEitherDirection_Returns404(bool iBlocked)
    {
        (Guid me, Guid other) = await PairAsync();
        (await (iBlocked ? BlockAsync(me, other) : BlockAsync(other, me))).EnsureSuccessStatusCode();

        using HttpResponseMessage response = await FollowAsync(me, other);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("summary")]
    [InlineData("followers")]
    [InlineData("following")]
    public async Task ReadsOfTheOtherProfile_Return404ToBothSides(string resource)
    {
        (Guid me, Guid other) = await PairAsync();
        (await BlockAsync(me, other)).EnsureSuccessStatusCode();

        using HttpResponseMessage blockerReads = await GetAsync(me, $"/api/social/users/{other}/{resource}");
        using HttpResponseMessage blockedReads = await GetAsync(other, $"/api/social/users/{me}/{resource}");

        blockerReads.StatusCode.Should().Be(HttpStatusCode.NotFound);
        blockedReads.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ListFollowers_OfAThirdProfile_LeavesOutWhoeverIsBlockedWithTheRequester()
    {
        (Guid me, Guid blocked) = await PairAsync();
        Guid owner = Guid.CreateVersion7();
        Guid visible = Guid.CreateVersion7();
        await factory.SeedProfileAsync(owner, ProfileVisibility.Public);
        await factory.SeedProfileAsync(visible, ProfileVisibility.Public);
        (await FollowAsync(blocked, owner)).EnsureSuccessStatusCode();
        (await FollowAsync(visible, owner)).EnsureSuccessStatusCode();
        (await BlockAsync(blocked, me)).EnsureSuccessStatusCode();

        PagedResponse<FollowListItemResponse>? followers = await factory.CreateAuthenticatedClient(me)
            .GetFromJsonAsync<PagedResponse<FollowListItemResponse>>(
                new Uri($"/api/social/users/{owner}/followers", UriKind.Relative));

        followers!.Items.Select(item => item.UserId).Should().Equal(visible);
        followers.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task InternalRelationship_ReportsTheBlockInEitherDirection()
    {
        (Guid me, Guid other) = await PairAsync();
        (await BlockAsync(other, me)).EnsureSuccessStatusCode();

        RelationshipResponse? relationship = await factory.CreateClient()
            .GetFromJsonAsync<RelationshipResponse>(new Uri($"/internal/relationships/{me}/{other}", UriKind.Relative));

        relationship.Should().Be(new RelationshipResponse(other, Follows: false, Blocked: true, BlockedByViewer: false));
    }

    [Fact]
    public async Task InternalRelationship_TellsTheBlockerThatTheBlockIsTheirs()
    {
        (Guid me, Guid other) = await PairAsync();
        (await BlockAsync(me, other)).EnsureSuccessStatusCode();

        RelationshipResponse? relationship = await factory.CreateClient()
            .GetFromJsonAsync<RelationshipResponse>(new Uri($"/internal/relationships/{me}/{other}", UriKind.Relative));

        relationship.Should().Be(new RelationshipResponse(other, Follows: false, Blocked: true, BlockedByViewer: true));
    }

    [Fact]
    public async Task InternalBatch_ResolvesEveryOwnerInOneCall()
    {
        (Guid me, Guid followed) = await PairAsync();
        Guid blocker = Guid.CreateVersion7();
        Guid stranger = Guid.CreateVersion7();
        await factory.SeedProfileAsync(blocker, ProfileVisibility.Public);
        await factory.SeedProfileAsync(stranger, ProfileVisibility.Public);
        (await FollowAsync(me, followed)).EnsureSuccessStatusCode();
        (await BlockAsync(blocker, me)).EnsureSuccessStatusCode();

        using HttpResponseMessage response = await factory.CreateClient().PostAsJsonAsync(
            "/internal/relationships/batch", new { viewerId = me, ownerIds = new[] { followed, blocker, stranger } });
        RelationshipResponse[]? relationships = await response.Content.ReadFromJsonAsync<RelationshipResponse[]>();

        relationships.Should().BeEquivalentTo(
        [
            new RelationshipResponse(followed, Follows: true, Blocked: false, BlockedByViewer: false),
            new RelationshipResponse(blocker, Follows: false, Blocked: true, BlockedByViewer: false),
            new RelationshipResponse(stranger, Follows: false, Blocked: false, BlockedByViewer: false)
        ]);
    }

    [Fact]
    public async Task InternalBatch_AboveTheCap_Returns400()
    {
        Guid[] owners = [.. Enumerable.Range(0, 101).Select(_ => Guid.CreateVersion7())];

        using HttpResponseMessage response = await factory.CreateClient().PostAsJsonAsync(
            "/internal/relationships/batch", new { viewerId = Guid.CreateVersion7(), ownerIds = owners });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Unblock_AnExistingBlock_Returns204AndAllowsFollowingAgain()
    {
        (Guid me, Guid other) = await PairAsync();
        (await BlockAsync(me, other)).EnsureSuccessStatusCode();

        using HttpResponseMessage response = await factory.CreateAuthenticatedClient(me)
            .DeleteAsync(new Uri($"/api/social/blocks/{other}", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await FollowAsync(me, other)).StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Unblock_WhatYouDidNotBlock_Returns404()
    {
        (Guid me, Guid other) = await PairAsync();
        (await BlockAsync(other, me)).EnsureSuccessStatusCode();

        using HttpResponseMessage response = await factory.CreateAuthenticatedClient(me)
            .DeleteAsync(new Uri($"/api/social/blocks/{other}", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ListBlocks_ShowsOnlyWhoIBlocked()
    {
        (Guid me, Guid blocked) = await PairAsync();
        Guid blocker = Guid.CreateVersion7();
        await factory.SeedProfileAsync(blocker, ProfileVisibility.Public);
        (await BlockAsync(me, blocked)).EnsureSuccessStatusCode();
        (await BlockAsync(blocker, me)).EnsureSuccessStatusCode();

        PagedResponse<BlockListItemResponse>? blocks = await factory.CreateAuthenticatedClient(me)
            .GetFromJsonAsync<PagedResponse<BlockListItemResponse>>(new Uri("/api/social/blocks", UriKind.Relative));

        blocks!.Items.Select(item => item.UserId).Should().Equal(blocked);
    }

    [Fact]
    public async Task Block_WithoutAToken_Returns401()
    {
        using HttpResponseMessage response = await factory.CreateClient()
            .PostAsJsonAsync("/api/social/blocks", new { userId = Guid.CreateVersion7() });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<(Guid Me, Guid Other)> PairAsync()
    {
        Guid me = Guid.CreateVersion7();
        Guid other = Guid.CreateVersion7();
        await factory.SeedProfileAsync(me, ProfileVisibility.Public);
        await factory.SeedProfileAsync(other, ProfileVisibility.Public);

        return (me, other);
    }

    private async Task<HttpResponseMessage> BlockAsync(Guid blockerId, Guid blockedId)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(blockerId);

        return await client.PostAsJsonAsync("/api/social/blocks", new { userId = blockedId });
    }

    private async Task<HttpResponseMessage> FollowAsync(Guid followerId, Guid followeeId)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(followerId);

        return await client.PostAsJsonAsync("/api/social/follows", new { userId = followeeId });
    }

    private async Task<HttpResponseMessage> GetAsync(Guid userId, string path)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(userId);

        return await client.GetAsync(new Uri(path, UriKind.Relative));
    }
}
