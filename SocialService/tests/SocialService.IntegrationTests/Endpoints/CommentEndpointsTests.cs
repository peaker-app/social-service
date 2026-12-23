using System.Net;
using System.Net.Http.Json;
using Common.Application.Pagination;
using Common.Contracts.Users;
using FluentAssertions;
using SocialService.Application.Comments;
using SocialService.Application.Feed.GetFeed;
using SocialService.Application.Notifications.GetMyNotifications;
using SocialService.Application.Users.ExportMySocialData;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class CommentEndpointsTests(SocialServiceApiFactory factory)
{
    private static readonly DateTime Base = new(2026, 12, 4, 9, 0, 0, DateTimeKind.Utc);

    private readonly Guid _adminId = Guid.CreateVersion7();

    [Fact]
    public async Task Add_ToAVisibleAscent_Returns201WithTheComment()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid author = Guid.CreateVersion7();

        HttpResponseMessage response = await AddAsync(author, ascentId, "  ¡Qué vistas!  ");
        CommentResponse? comment = await response.Content.ReadFromJsonAsync<CommentResponse>();

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        comment.Should().BeEquivalentTo(new
        {
            AscentId = ascentId,
            AuthorId = author,
            Body = "¡Qué vistas!",
            EditedAtUtc = (DateTime?)null,
            IsHidden = false,
            CanEdit = true,
            CanDelete = true
        });
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Add_WithoutText_Returns400BodyEmpty(string body)
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");

        HttpResponseMessage response = await AddAsync(Guid.CreateVersion7(), ascentId, body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Comment.BodyEmpty");
    }

    [Fact]
    public async Task Add_LongerThan1000_Returns400BodyTooLong()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");

        HttpResponseMessage response = await AddAsync(Guid.CreateVersion7(), ascentId, new string('x', 1001));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Comment.BodyTooLong");
    }

    [Fact]
    public async Task Add_TheEleventhInAMinute_Returns429()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid author = Guid.CreateVersion7();

        for (int index = 0; index < 10; index++)
        {
            (await AddAsync(author, ascentId, $"Comentario {index}")).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        HttpResponseMessage response = await AddAsync(author, ascentId, "Uno más");

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await factory.CountCommentsAsync(authorId: author)).Should().Be(10);
    }

    [Theory]
    [InlineData(ProfileVisibility.Public, "Private")]
    [InlineData(ProfileVisibility.Public, "FollowersOnly")]
    [InlineData(ProfileVisibility.Private, "Public")]
    public async Task Add_ToWhatAStrangerCannotSee_Returns404(ProfileVisibility profile, string visibility)
    {
        (_, Guid ascentId) = await AscentAsync(profile, visibility);

        (await AddAsync(Guid.CreateVersion7(), ascentId, "Hola")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Add_AsAFollowerOfAFollowersOnlyAscent_Returns201()
    {
        (Guid owner, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "FollowersOnly");
        Guid follower = await AcceptedFollowerAsync(owner);

        (await AddAsync(follower, ascentId, "Hola")).StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Add_WithoutToken_Returns401()
    {
        using HttpClient anonymous = factory.CreateClient();

        HttpResponseMessage response = await anonymous.PostAsJsonAsync(CommentsRoute(Guid.CreateVersion7()), new { body = "x" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task List_ChronologicalAndPagedWithTheScriptReturnedAsText()
    {
        (Guid owner, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid first = Guid.CreateVersion7();
        Guid second = Guid.CreateVersion7();
        await AddAsync(first, ascentId, "<script>alert(1)</script>");
        await AddAsync(second, ascentId, "Segundo");
        await AddAsync(owner, ascentId, "Tercero");

        PagedResult<CommentResponse> firstPage = await ReadAsync(null, ascentId, "page=1&size=2");
        PagedResult<CommentResponse> secondPage = await ReadAsync(null, ascentId, "page=2&size=2");

        firstPage.TotalCount.Should().Be(3);
        firstPage.Items.Select(comment => comment.Body).Should().Equal("<script>alert(1)</script>", "Segundo");
        secondPage.Items.Select(comment => comment.Body).Should().Equal("Tercero");
        firstPage.Items.Should().OnlyContain(comment => !comment.CanEdit && !comment.CanDelete);
    }

    [Fact]
    public async Task List_TellsEachViewerWhatTheyMayDo()
    {
        (Guid owner, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid author = Guid.CreateVersion7();
        await AddAsync(author, ascentId, "Hola");

        CommentResponse forAuthor = (await ReadAsync(author, ascentId)).Items.Single();
        CommentResponse forOwner = (await ReadAsync(owner, ascentId)).Items.Single();
        CommentResponse forStranger = (await ReadAsync(Guid.CreateVersion7(), ascentId)).Items.Single();

        (forAuthor.CanEdit, forAuthor.CanDelete).Should().Be((true, true));
        (forOwner.CanEdit, forOwner.CanDelete).Should().Be((false, true));
        (forStranger.CanEdit, forStranger.CanDelete).Should().Be((false, false));
    }

    [Fact]
    public async Task List_OfAnAscentYouCannotSee_Returns404()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "FollowersOnly");
        using HttpClient anonymous = factory.CreateClient();

        (await anonymous.GetAsync(CommentsRoute(ascentId))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task List_AfterTheAscentTurnsPrivate_KeepsTheCommentsForWhoeverStillSeesIt()
    {
        (Guid owner, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        await AddAsync(Guid.CreateVersion7(), ascentId, "Hola");
        await ChangeVisibilityAsync(owner, ascentId, "Private", Base.AddMinutes(5));

        using HttpClient anonymous = factory.CreateClient();
        (await anonymous.GetAsync(CommentsRoute(ascentId))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ReadAsync(owner, ascentId)).Items.Should().ContainSingle();

        await ChangeVisibilityAsync(owner, ascentId, "Public", Base.AddMinutes(10));
        (await ReadAsync(null, ascentId)).Items.Should().ContainSingle();
    }

    [Fact]
    public async Task Edit_YourOwn_Returns204AndMarksItEdited()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid author = Guid.CreateVersion7();
        CommentResponse comment = await AddedAsync(author, ascentId, "Original");

        HttpResponseMessage response = await EditAsync(author, comment.Id, "Corregido");
        CommentResponse edited = (await ReadAsync(null, ascentId)).Items.Single();

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        edited.Body.Should().Be("Corregido");
        edited.EditedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task Edit_SomeoneElsesComment_EvenAsTheAscentOwner_Returns404()
    {
        (Guid owner, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        CommentResponse comment = await AddedAsync(Guid.CreateVersion7(), ascentId, "Original");

        (await EditAsync(owner, comment.Id, "Cambiado")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await EditAsync(Guid.CreateVersion7(), comment.Id, "Cambiado")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Edit_AHiddenComment_Returns409AndItsAuthorSeesItMarked()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid author = Guid.CreateVersion7();
        CommentResponse comment = await AddedAsync(author, ascentId, "Insulto");
        (await HideAsync(comment.Id)).EnsureSuccessStatusCode();

        HttpResponseMessage response = await EditAsync(author, comment.Id, "Perdón");
        CommentResponse forAuthor = (await ReadAsync(author, ascentId)).Items.Single();

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        forAuthor.IsHidden.Should().BeTrue();
        forAuthor.CanEdit.Should().BeFalse();
        (await ReadAsync(null, ascentId)).Items.Should().BeEmpty();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Delete_ByTheAuthorOrTheAscentOwner_Returns204(bool byOwner)
    {
        (Guid owner, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid author = Guid.CreateVersion7();
        CommentResponse comment = await AddedAsync(author, ascentId, "Hola");

        HttpResponseMessage response = await DeleteAsync(byOwner ? owner : author, comment.Id);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await factory.CountCommentsAsync(ascentId)).Should().Be(0);
    }

    [Fact]
    public async Task Delete_BySomeoneElse_Returns404AndKeepsIt()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        CommentResponse comment = await AddedAsync(Guid.CreateVersion7(), ascentId, "Hola");

        (await DeleteAsync(Guid.CreateVersion7(), comment.Id)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await factory.CountCommentsAsync(ascentId)).Should().Be(1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task List_HidesAuthorsWithABlockTowardsTheViewer(bool viewerBlocks)
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid author = Guid.CreateVersion7();
        Guid viewer = Guid.CreateVersion7();
        await factory.SeedProfileAsync(author, ProfileVisibility.Public);
        await factory.SeedProfileAsync(viewer, ProfileVisibility.Public);
        await AddAsync(author, ascentId, "Hola");
        (await (viewerBlocks ? BlockAsync(viewer, author) : BlockAsync(author, viewer))).EnsureSuccessStatusCode();

        (await ReadAsync(viewer, ascentId)).Items.Should().BeEmpty();
        (await ReadAsync(null, ascentId)).Items.Should().ContainSingle();
    }

    [Fact]
    public async Task List_ABlockBetweenTheAuthorAndTheOwner_HidesTheCommentFromEveryoneUntilUnblocked()
    {
        (Guid owner, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid author = Guid.CreateVersion7();
        await factory.SeedProfileAsync(author, ProfileVisibility.Public);
        await AddAsync(author, ascentId, "Comentario de acoso");
        (await BlockAsync(owner, author)).EnsureSuccessStatusCode();

        (await ReadAsync(null, ascentId)).Items.Should().BeEmpty();
        (await ReadAsync(Guid.CreateVersion7(), ascentId)).Items.Should().BeEmpty();
        (await factory.CountCommentsAsync(ascentId)).Should().Be(1);

        (await UnblockAsync(owner, author)).EnsureSuccessStatusCode();
        (await ReadAsync(null, ascentId)).Items.Should().ContainSingle();
    }

    [Fact]
    public async Task List_CommentsFromAHiddenProfile_AreGoneForEveryoneButItsOwner()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid author = Guid.CreateVersion7();
        await factory.SeedProfileAsync(author, ProfileVisibility.Public);
        await AddAsync(author, ascentId, "Hola");
        (await HideAsync(author, "Profile")).EnsureSuccessStatusCode();

        (await ReadAsync(null, ascentId)).Items.Should().BeEmpty();
        (await ReadAsync(author, ascentId)).Items.Should().ContainSingle();
    }

    [Fact]
    public async Task Feed_CommentCountMatchesWhatTheFollowerSeesInTheThread()
    {
        (Guid owner, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid follower = await AcceptedFollowerAsync(owner);
        Guid blockedByOwner = Guid.CreateVersion7();
        await factory.SeedProfileAsync(blockedByOwner, ProfileVisibility.Public);
        await AddAsync(Guid.CreateVersion7(), ascentId, "Visible");
        CommentResponse hidden = await AddedAsync(Guid.CreateVersion7(), ascentId, "Oculto");
        await AddAsync(blockedByOwner, ascentId, "Bloqueado");
        (await HideAsync(hidden.Id)).EnsureSuccessStatusCode();
        (await BlockAsync(owner, blockedByOwner)).EnsureSuccessStatusCode();

        FeedItemResponse item = (await FeedAsync(follower)).Items.Single(entry => entry.AscentId == ascentId);

        item.CommentCount.Should().Be(1);
        (await ReadAsync(follower, ascentId)).TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task Report_AComment_ThenHidingItNotifiesItsAuthorWithTheAscent()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid author = Guid.CreateVersion7();
        Guid reporter = Guid.CreateVersion7();
        CommentResponse comment = await AddedAsync(author, ascentId, "Spam");
        using HttpClient reporterClient = factory.CreateAuthenticatedClient(reporter);

        HttpResponseMessage filed = await reporterClient.PostAsJsonAsync(
            "/api/social/reports", new { targetType = "Comment", targetId = comment.Id, reason = "Spam" });
        (await HideAsync(comment.Id)).EnsureSuccessStatusCode();
        NotificationResponse notification = (await NotificationsAsync(author)).Single();

        filed.StatusCode.Should().Be(HttpStatusCode.Accepted);
        notification.Payload.GetProperty("targetType").GetString().Should().Be("Comment");
        notification.Payload.GetProperty("ascentId").GetGuid().Should().Be(ascentId);
        notification.Payload.ToString().Should().NotContain(reporter.ToString());
    }

    [Fact]
    public async Task Report_YourOwnCommentIs400_AndOneYouCannotSeeIs404()
    {
        (Guid owner, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "FollowersOnly");
        CommentResponse comment = await AddedAsync(owner, ascentId, "Mío");
        using HttpClient ownerClient = factory.CreateAuthenticatedClient(owner);
        using HttpClient strangerClient = factory.CreateAuthenticatedClient(Guid.CreateVersion7());
        object body = new { targetType = "Comment", targetId = comment.Id, reason = "Spam" };

        (await ownerClient.PostAsJsonAsync("/api/social/reports", body)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await strangerClient.PostAsJsonAsync("/api/social/reports", body)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AscentDeleted_RemovesItsComments()
    {
        (Guid owner, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        await AddAsync(Guid.CreateVersion7(), ascentId, "Hola");

        await factory.PublishAsync(FeedEvents.Deleted(ascentId, owner, Base.AddMinutes(5)));

        (await factory.WaitForCommentCountAsync(0, ascentId)).Should().BeTrue();
    }

    [Fact]
    public async Task UserDeleted_RemovesWhatTheyWroteAndTheExportListsIt()
    {
        (_, Guid ascentId) = await AscentAsync(ProfileVisibility.Public, "Public");
        Guid author = Guid.CreateVersion7();
        await AddAsync(author, ascentId, "Para exportar");

        SocialExportResponse export = await ExportAsync(author);
        await factory.PublishUserDeletedAsync(new UserDeleted
        {
            MessageId = Guid.CreateVersion7(),
            UserId = author,
            OccurredAtUtc = DateTime.UtcNow
        });

        export.Comments.Should().ContainSingle(comment => comment.AscentId == ascentId && comment.Body == "Para exportar");
        (await factory.WaitForCommentCountAsync(0, authorId: author)).Should().BeTrue();
    }

    private static Uri CommentsRoute(Guid ascentId, string? query = null) =>
        new($"/api/social/ascents/{ascentId}/comments{(query is null ? string.Empty : "?" + query)}", UriKind.Relative);

    private static Uri CommentRoute(Guid commentId) => new($"/api/social/comments/{commentId}", UriKind.Relative);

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

    private async Task<HttpResponseMessage> AddAsync(Guid author, Guid ascentId, string body)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(author);

        return await client.PostAsJsonAsync(CommentsRoute(ascentId), new { body });
    }

    private async Task<CommentResponse> AddedAsync(Guid author, Guid ascentId, string body)
    {
        HttpResponseMessage response = await AddAsync(author, ascentId, body);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<CommentResponse>())!;
    }

    private async Task<HttpResponseMessage> EditAsync(Guid editor, Guid commentId, string body)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(editor);

        return await client.PutAsJsonAsync(CommentRoute(commentId), new { body });
    }

    private async Task<HttpResponseMessage> DeleteAsync(Guid requester, Guid commentId)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(requester);

        return await client.DeleteAsync(CommentRoute(commentId));
    }

    private async Task<HttpResponseMessage> BlockAsync(Guid blocker, Guid blocked)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(blocker);

        return await client.PostAsJsonAsync("/api/social/blocks", new { userId = blocked });
    }

    private async Task<HttpResponseMessage> UnblockAsync(Guid blocker, Guid blocked)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(blocker);

        return await client.DeleteAsync(new Uri($"/api/social/blocks/{blocked}", UriKind.Relative));
    }

    private async Task<HttpResponseMessage> HideAsync(Guid targetId, string targetType = "Comment")
    {
        using HttpClient admin = factory.CreateAdminClient(_adminId);

        return await admin.PostAsJsonAsync("/api/admin/social/moderation/hide", new
        {
            targetType,
            targetId,
            reason = "Harassment",
            statement = "Incumple las condiciones de uso."
        });
    }

    private async Task<PagedResult<CommentResponse>> ReadAsync(Guid? viewer, Guid ascentId, string? query = null)
    {
        using HttpClient client = viewer is Guid id ? factory.CreateAuthenticatedClient(id) : factory.CreateClient();
        HttpResponseMessage response = await client.GetAsync(CommentsRoute(ascentId, query));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<PagedResult<CommentResponse>>())!;
    }

    private async Task<CursorPage<FeedItemResponse>> FeedAsync(Guid viewer)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(viewer);

        return (await client.GetFromJsonAsync<CursorPage<FeedItemResponse>>("/api/social/feed"))!;
    }

    private async Task<IReadOnlyList<NotificationResponse>> NotificationsAsync(Guid recipient)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(recipient);

        return (await client.GetFromJsonAsync<CursorPage<NotificationResponse>>("/api/social/notifications"))!.Items;
    }

    private async Task<SocialExportResponse> ExportAsync(Guid userId)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(userId);

        return (await client.GetFromJsonAsync<SocialExportResponse>("/api/social/me/export"))!;
    }
}
