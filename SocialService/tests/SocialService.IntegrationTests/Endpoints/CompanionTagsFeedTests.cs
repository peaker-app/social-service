using System.Net;
using System.Net.Http.Json;
using Common.Contracts.Ascents;
using Common.Contracts.Users;
using FluentAssertions;
using SocialService.Application.Feed.GetFeed;
using SocialService.Application.Notifications.GetMyNotifications;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class CompanionTagsFeedTests(SocialServiceApiFactory factory)
{
    private static readonly DateTime Base = new(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Feed_APublicAscentTaggingSomeoneIFollow_ShowsUpWithTheTag()
    {
        (Guid me, Guid friend) = await FollowingAsync();
        Guid author = await UserAsync();

        Guid ascentId = await RegisterAsync(author, "Public", friend);

        FeedItemResponse item = (await FeedAsync(me)).Single(entry => entry.AscentId == ascentId);
        item.UserId.Should().Be(author);
        item.CompanionIds.Should().Equal(friend);
    }

    [Fact]
    public async Task Feed_MyOwnAscentTaggingSomeoneIFollow_ShowsUpOnce()
    {
        (Guid me, Guid friend) = await FollowingAsync();

        Guid ascentId = await RegisterAsync(me, "Public", friend);

        (await FeedIdsAsync(me)).Should().Equal(ascentId);
    }

    [Fact]
    public async Task Feed_AFollowersOnlyAscentTaggingSomeoneIFollow_StaysOutUnlessIFollowTheAuthor()
    {
        (Guid me, Guid friend) = await FollowingAsync();
        Guid author = await UserAsync();

        Guid ascentId = await RegisterAsync(author, "FollowersOnly", friend);
        (await FeedIdsAsync(me)).Should().NotContain(ascentId);

        await FollowAsync(me, author);
        (await FeedIdsAsync(me)).Should().ContainSingle(id => id == ascentId);
    }

    [Fact]
    public async Task Feed_APublicAscentOfAPrivateProfile_StaysOutForFollowersOfTheTagged()
    {
        (Guid me, Guid friend) = await FollowingAsync();
        Guid author = await UserAsync(ProfileVisibility.Private);

        Guid ascentId = await RegisterAsync(author, "Public", friend);

        (await FeedIdsAsync(me)).Should().NotContain(ascentId);
    }

    [Fact]
    public async Task Feed_OfTheTaggedThemselves_ShowsAFollowersOnlyAscentOfAnAuthorTheyDoNotFollow()
    {
        Guid me = await UserAsync();
        Guid author = await UserAsync();

        Guid ascentId = await RegisterAsync(author, "FollowersOnly", me);

        (await FeedAsync(me)).Single(entry => entry.AscentId == ascentId).CompanionIds.Should().Equal(me);
    }

    [Fact]
    public async Task Feed_AnAscentOfSomeoneIFollowTaggingSomeoneIFollow_AppearsOnce()
    {
        (Guid me, Guid friend) = await FollowingAsync();
        Guid author = await UserAsync();
        await FollowAsync(me, author);

        Guid ascentId = await RegisterAsync(author, "Public", friend);

        (await FeedIdsAsync(me)).Count(id => id == ascentId).Should().Be(1);
    }

    [Fact]
    public async Task Feed_ABlockBetweenAuthorAndTagged_HidesTheTagAndTheEntryItBrought()
    {
        (Guid me, Guid friend) = await FollowingAsync();
        Guid author = await UserAsync();
        Guid followedAuthor = await UserAsync();
        await FollowAsync(me, followedAuthor);
        Guid viaTag = await RegisterAsync(author, "Public", friend);
        Guid viaFollow = await RegisterAsync(followedAuthor, "Public", friend);

        await BlockAsync(friend, author);
        await BlockAsync(friend, followedAuthor);

        IReadOnlyList<FeedItemResponse> feed = await FeedAsync(me);
        feed.Should().NotContain(entry => entry.AscentId == viaTag);
        feed.Single(entry => entry.AscentId == viaFollow).CompanionIds.Should().BeEmpty();
    }

    [Fact]
    public async Task Feed_ATaggedProfileHiddenByModeration_HidesTheTagAndTheEntryItBrought()
    {
        (Guid me, Guid friend) = await FollowingAsync();
        Guid author = await UserAsync();
        Guid ascentId = await RegisterAsync(author, "Public", friend);

        await factory.ExecuteSqlAsync($"UPDATE profile_directory SET moderation_status = 'Hidden' WHERE user_id = '{friend}'");

        (await FeedIdsAsync(me)).Should().NotContain(ascentId);
    }

    [Fact]
    public async Task Tagging_NotifiesTheTaggedOnceAndRemovingTheTagWithdrawsIt()
    {
        Guid tagged = await UserAsync();
        Guid author = await UserAsync();
        Guid ascentId = Guid.CreateVersion7();
        AscentRegistered registered = Registered(ascentId, author, "Public", tagged);
        await factory.PublishAsync(registered);
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.CompanionIds.Count == 1);

        NotificationResponse notice = (await NoticesAsync(tagged)).Single();
        notice.Should().BeEquivalentTo(new { Type = "CompanionTagged", ActorId = author, SubjectType = "Ascent", SubjectId = ascentId });
        notice.Payload.GetProperty("peakName").GetString().Should().Be("Aneto");

        await factory.PublishAsync(registered with { MessageId = Guid.CreateVersion7(), OccurredAtUtc = Base.AddMinutes(1) });
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.LastEventAtUtc == Base.AddMinutes(1));
        (await NoticesAsync(tagged)).Should().ContainSingle();

        await UpdateAsync(ascentId, author, Base.AddMinutes(2));
        (await NoticesAsync(tagged)).Should().BeEmpty();
    }

    [Fact]
    public async Task Tagging_AfterBeingRemoved_NotifiesAgainWithASingleNotice()
    {
        Guid tagged = await UserAsync();
        Guid author = await UserAsync();
        Guid ascentId = await RegisterAsync(author, "Public", tagged);
        await UpdateAsync(ascentId, author, Base.AddMinutes(1));

        await UpdateAsync(ascentId, author, Base.AddMinutes(2), tagged);

        (await NoticesAsync(tagged)).Should().ContainSingle(notice => notice.Type == "CompanionTagged");
    }

    [Fact]
    public async Task Tagging_AnAscentDeletedLater_WithdrawsTheNoticeAndTheTags()
    {
        Guid tagged = await UserAsync();
        Guid author = await UserAsync();
        Guid ascentId = await RegisterAsync(author, "Public", tagged);

        await factory.PublishAsync(FeedEvents.Deleted(ascentId, author, Base.AddMinutes(1)));
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.IsDeleted);

        (await factory.ReadFeedAscentAsync(ascentId))!.CompanionIds.Should().BeEmpty();
        (await NoticesAsync(tagged)).Should().BeEmpty();
    }

    [Fact]
    public async Task Tagging_ABlockFromTheTagged_HidesTheNotice()
    {
        Guid tagged = await UserAsync();
        Guid author = await UserAsync();
        await RegisterAsync(author, "Public", tagged);

        await BlockAsync(tagged, author);

        (await NoticesAsync(tagged)).Should().BeEmpty();
    }

    [Fact]
    public async Task Kudo_FromTheTaggedOnAFollowersOnlyAscent_IsAcceptedAndAStrangerGets404()
    {
        Guid tagged = await UserAsync();
        Guid stranger = await UserAsync();
        Guid author = await UserAsync();
        Guid ascentId = await RegisterAsync(author, "FollowersOnly", tagged);

        (await PutKudoAsync(tagged, ascentId)).IsSuccessStatusCode.Should().BeTrue();
        (await PutKudoAsync(stranger, ascentId)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UserDeleted_OfTheTagged_RemovesTheirTags()
    {
        Guid tagged = await UserAsync();
        Guid other = await UserAsync();
        Guid author = await UserAsync();
        Guid ascentId = await RegisterAsync(author, "Public", tagged, other);

        await factory.PublishUserDeletedAsync(new UserDeleted { MessageId = Guid.CreateVersion7(), UserId = tagged, OccurredAtUtc = DateTime.UtcNow });
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.CompanionIds.Count == 1);

        (await factory.ReadFeedAscentAsync(ascentId))!.CompanionIds.Should().Equal(other);
    }

    private static AscentRegistered Registered(Guid ascentId, Guid author, string visibility, params Guid[] companions) =>
        FeedEvents.Registered(ascentId, author, visibility, Base) with { CompanionIds = companions };

    private async Task<Guid> RegisterAsync(Guid author, string visibility, params Guid[] companions)
    {
        Guid ascentId = Guid.CreateVersion7();
        await factory.PublishAsync(Registered(ascentId, author, visibility, companions));
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.RegisteredAtUtc is not null);

        return ascentId;
    }

    private async Task UpdateAsync(Guid ascentId, Guid author, DateTime at, params Guid[] companions)
    {
        await factory.PublishAsync(FeedEvents.Updated(ascentId, author, "Public", at) with { CompanionIds = companions });
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.LastEventAtUtc == at);
    }

    private async Task<Guid> UserAsync(ProfileVisibility visibility = ProfileVisibility.Public)
    {
        Guid userId = Guid.CreateVersion7();
        await factory.SeedProfileAsync(userId, visibility);

        return userId;
    }

    private async Task<(Guid Me, Guid Friend)> FollowingAsync()
    {
        Guid me = await UserAsync();
        Guid friend = await UserAsync();
        await FollowAsync(me, friend);

        return (me, friend);
    }

    private async Task FollowAsync(Guid follower, Guid followee)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(follower);
        (await client.PostAsJsonAsync("/api/social/follows", new { userId = followee })).EnsureSuccessStatusCode();
    }

    private async Task BlockAsync(Guid blocker, Guid blocked)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(blocker);
        (await client.PostAsJsonAsync("/api/social/blocks", new { userId = blocked })).EnsureSuccessStatusCode();
    }

    private async Task<HttpResponseMessage> PutKudoAsync(Guid giver, Guid ascentId)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(giver);

        return await client.PutAsync(new Uri($"/api/social/ascents/{ascentId}/kudos", UriKind.Relative), null);
    }

    private async Task<IReadOnlyList<FeedItemResponse>> FeedAsync(Guid viewerId)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(viewerId);

        return (await client.GetFromJsonAsync<CursorPage<FeedItemResponse>>("/api/social/feed?size=50"))!.Items;
    }

    private async Task<IReadOnlyList<Guid>> FeedIdsAsync(Guid viewerId) =>
        [.. (await FeedAsync(viewerId)).Select(item => item.AscentId)];

    private async Task<IReadOnlyList<NotificationResponse>> NoticesAsync(Guid recipientId)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(recipientId);

        return (await client.GetFromJsonAsync<CursorPage<NotificationResponse>>("/api/social/notifications?size=50"))!.Items;
    }
}
