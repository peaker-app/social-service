using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Common.Application.Pagination;
using Common.Contracts.Users;
using FluentAssertions;
using SocialService.Application.Feed.GetFeed;
using SocialService.Application.Moderation.AnonymizeExpiredNotifiers;
using SocialService.Application.Moderation.FileReport;
using SocialService.Application.Moderation.ListModerationActions;
using SocialService.Application.Moderation.ModerateContent;
using SocialService.Application.Moderation.SubmitNotice;
using SocialService.Application.Notifications.GetMyNotifications;
using SocialService.Application.Users.ExportMySocialData;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Moderation;
using SocialService.Domain.Profiles;
using SocialService.Infrastructure.Mail;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class ModerationEndpointsTests(SocialServiceApiFactory factory)
{
    private const string HideRoute = "/api/admin/social/moderation/hide";
    private const string RestoreRoute = "/api/admin/social/moderation/restore";
    private const string NotificationsRoute = "/api/social/notifications";

    private static readonly DateTime Base = new(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc);

    private readonly Guid _adminId = Guid.CreateVersion7();

    [Fact]
    public async Task Hide_AReportedAscent_LeavesTraceNotifiesTheOwnerAndPublishes()
    {
        (Guid owner, Guid ascentId) = await AscentAsync();
        Guid reporter = Guid.CreateVersion7();
        Guid reportId = await FileAsync(reporter, new { targetType = "Ascent", targetId = ascentId, reason = "HateSpeech" });

        HttpResponseMessage response = await ModerateAsync(HideRoute, Body("Ascent", ascentId, reportId));
        ModerationDecisionResponse decision = (await response.Content.ReadFromJsonAsync<ModerationDecisionResponse>())!;
        NotificationResponse notification = (await NotificationsOfAsync(owner)).Items.Single();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        decision.Should().BeEquivalentTo(new { Action = "Hide", TargetType = "Ascent", TargetId = ascentId, OwnerId = owner, ReportId = (Guid?)reportId });
        (await factory.ReadFeedAscentAsync(ascentId))!.ModerationStatus.Should().Be(FeedModerationStatus.Hidden);
        (await factory.ReadReportAsync(reportId))!.Resolution.Should().Be(ReportResolution.ActionTaken);
        (await factory.WaitForPublishedModerationAsync(decision.ActionId)).Should().BeTrue();
        notification.Should().BeEquivalentTo(new { Type = "ModerationDecision", ActorId = (Guid?)null, SubjectId = decision.ActionId });
        notification.Payload.GetProperty("origin").GetString().Should().Be("UserReport");
        notification.Payload.GetRawText().Should().NotContain(reporter.ToString());
    }

    [Fact]
    public async Task Hide_AnAscent_TakesItOutOfKudosAndTheFeed()
    {
        (Guid owner, Guid ascentId) = await AscentAsync();
        Guid follower = await AcceptedFollowerAsync(owner);

        (await ModerateAsync(HideRoute, Body("Ascent", ascentId))).EnsureSuccessStatusCode();
        using HttpClient followerClient = factory.CreateAuthenticatedClient(follower);
        CursorPage<FeedItemResponse> feed = (await followerClient.GetFromJsonAsync<CursorPage<FeedItemResponse>>(
            new Uri("/api/social/feed", UriKind.Relative)))!;

        (await followerClient.PutAsync(new Uri($"/api/social/ascents/{ascentId}/kudos", UriKind.Relative), null))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        feed.Items.Should().NotContain(item => item.AscentId == ascentId);
    }

    [Fact]
    public async Task Restore_BringsTheAscentBackAndNotifiesAgain()
    {
        (Guid owner, Guid ascentId) = await AscentAsync();
        (await ModerateAsync(HideRoute, Body("Ascent", ascentId))).EnsureSuccessStatusCode();

        HttpResponseMessage response = await ModerateAsync(RestoreRoute, Body("Ascent", ascentId));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await factory.ReadFeedAscentAsync(ascentId))!.ModerationStatus.Should().Be(FeedModerationStatus.Visible);
        (await NotificationsOfAsync(owner)).Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task Hide_Twice_IsIdempotentButKeepsBothTraces()
    {
        (_, Guid ascentId) = await AscentAsync();

        (await ModerateAsync(HideRoute, Body("Ascent", ascentId))).EnsureSuccessStatusCode();
        (await ModerateAsync(HideRoute, Body("Ascent", ascentId))).EnsureSuccessStatusCode();
        using HttpClient admin = factory.CreateAdminClient(_adminId);
        PagedResult<ModerationActionListItemResponse> actions = (await admin.GetFromJsonAsync<PagedResult<ModerationActionListItemResponse>>(
            new Uri("/api/admin/social/moderation/actions?size=100", UriKind.Relative)))!;

        (await factory.ReadFeedAscentAsync(ascentId))!.ModerationStatus.Should().Be(FeedModerationStatus.Hidden);
        actions.Items.Count(action => action.TargetId == ascentId && action.Action == "Hide").Should().Be(2);
    }

    [Fact]
    public async Task Hide_AProfile_MakesItNotFoundForEveryoneButItsOwner()
    {
        (Guid owner, Guid ascentId) = await AscentAsync();
        Guid follower = await AcceptedFollowerAsync(owner);

        (await ModerateAsync(HideRoute, Body("Profile", owner))).EnsureSuccessStatusCode();
        using HttpClient followerClient = factory.CreateAuthenticatedClient(follower);
        using HttpClient ownerClient = factory.CreateAuthenticatedClient(owner);
        CursorPage<FeedItemResponse> feed = (await followerClient.GetFromJsonAsync<CursorPage<FeedItemResponse>>(
            new Uri("/api/social/feed", UriKind.Relative)))!;

        (await followerClient.GetAsync(SummaryRoute(owner))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await followerClient.GetAsync(new Uri($"/api/social/users/{owner}/followers", UriKind.Relative)))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ownerClient.GetAsync(SummaryRoute(owner))).StatusCode.Should().Be(HttpStatusCode.OK);
        feed.Items.Should().NotContain(item => item.AscentId == ascentId);
        (await factory.ReadProfileAsync(owner))!.IsHidden.Should().BeTrue();
    }

    [Fact]
    public async Task Hide_AProfile_RejectsNewFollows()
    {
        Guid owner = await ProfileAsync();
        (await ModerateAsync(HideRoute, Body("Profile", owner))).EnsureSuccessStatusCode();
        using HttpClient stranger = factory.CreateAuthenticatedClient(Guid.CreateVersion7());

        HttpResponseMessage response = await stranger.PostAsJsonAsync("/api/social/follows", new { userId = owner });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Restore_AProfile_MakesItVisibleAgain()
    {
        Guid owner = await ProfileAsync();
        (await ModerateAsync(HideRoute, Body("Profile", owner))).EnsureSuccessStatusCode();

        (await ModerateAsync(RestoreRoute, Body("Profile", owner))).EnsureSuccessStatusCode();
        using HttpClient stranger = factory.CreateClient();

        (await stranger.GetAsync(SummaryRoute(owner))).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Hide_TheTargetOfANotice_BindsItAndWritesTheDecision()
    {
        (Guid owner, Guid ascentId) = await AscentAsync();
        using HttpClient anonymous = factory.CreateClient();
        HttpResponseMessage submitted = await anonymous.PostAsJsonAsync("/api/social/notices", new
        {
            name = "Bea", email = "bea@example.com", contentUrl = $"https://peaker.io/es/ascents/{ascentId}",
            reason = "IllegalContent", explanation = "Contenido ilícito", goodFaith = true
        });
        Guid reference = (await submitted.Content.ReadFromJsonAsync<NoticeReceivedResponse>())!.Reference;

        (await ModerateAsync(HideRoute, Body("Ascent", ascentId, reference))).EnsureSuccessStatusCode();
        NotificationResponse notification = (await NotificationsOfAsync(owner)).Items.Single();

        (await factory.MailSender.WaitForAsync(reference, NoticeMailKind.ActionTaken))!.Locale.Should().BeNull();
        (await factory.ReadReportAsync(reference)).Should().BeEquivalentTo(new { TargetId = (Guid?)ascentId, TargetOwnerId = (Guid?)owner });
        notification.Payload.GetProperty("origin").GetString().Should().Be("ExternalNotice");
    }

    [Fact]
    public async Task Hide_APhoto_UsesTheAscentToFindItsOwner()
    {
        (Guid owner, Guid ascentId) = await AscentAsync();
        Guid photoId = Guid.CreateVersion7();

        HttpResponseMessage response = await ModerateAsync(HideRoute, new
        {
            targetType = "Photo", targetId = photoId, ascentId, reason = "PersonalData", statement = "Aparece un tercero"
        });
        ModerationDecisionResponse decision = (await response.Content.ReadFromJsonAsync<ModerationDecisionResponse>())!;
        NotificationResponse notification = (await NotificationsOfAsync(owner)).Items.Single();

        decision.OwnerId.Should().Be(owner);
        notification.Payload.GetProperty("ascentId").GetGuid().Should().Be(ascentId);
        (await factory.ReadFeedAscentAsync(ascentId))!.ModerationStatus.Should().Be(FeedModerationStatus.Visible);
    }

    [Fact]
    public async Task Hide_WithoutStatement_Returns400()
    {
        (_, Guid ascentId) = await AscentAsync();

        HttpResponseMessage response = await ModerateAsync(HideRoute, new { targetType = "Ascent", targetId = ascentId, reason = "Spam", statement = "" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Hide_AnUnknownTarget_Returns404()
    {
        HttpResponseMessage response = await ModerateAsync(HideRoute, Body("Ascent", Guid.CreateVersion7()));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Hide_WithAResolvedReport_Returns409()
    {
        Guid target = await ProfileAsync();
        Guid reportId = await FileAsync(Guid.CreateVersion7(), new { targetType = "Profile", targetId = target, reason = "Spam" });
        (await ModerateAsync(HideRoute, Body("Profile", target, reportId))).EnsureSuccessStatusCode();

        HttpResponseMessage response = await ModerateAsync(HideRoute, Body("Profile", target, reportId));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Hide_WithAReportAboutAnotherTarget_Returns400()
    {
        Guid reported = await ProfileAsync();
        Guid other = await ProfileAsync();
        Guid reportId = await FileAsync(Guid.CreateVersion7(), new { targetType = "Profile", targetId = reported, reason = "Spam" });

        HttpResponseMessage response = await ModerateAsync(HideRoute, Body("Profile", other, reportId));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await factory.ReadProfileAsync(other))!.IsHidden.Should().BeFalse();
    }

    [Fact]
    public async Task Moderation_WithoutTheAdminRole_Returns403()
    {
        using HttpClient member = factory.CreateAuthenticatedClient(Guid.CreateVersion7());

        HttpResponseMessage response = await member.PostAsJsonAsync(HideRoute, Body("Ascent", Guid.CreateVersion7()));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("UPDATE moderation_actions SET statement = 'otra'")]
    [InlineData("DELETE FROM moderation_actions")]
    [InlineData("TRUNCATE moderation_actions")]
    public async Task ModerationActions_CannotBeChangedOrErased(string sql)
    {
        (_, Guid ascentId) = await AscentAsync();
        (await ModerateAsync(HideRoute, Body("Ascent", ascentId))).EnsureSuccessStatusCode();

        Func<Task> change = () => factory.ExecuteSqlAsync(sql);

        await change.Should().ThrowAsync<Exception>().WithMessage("*solo admite inserciones*");
    }

    [Fact]
    public async Task Notifications_AreOnlyTheOwnAndPageByCursor()
    {
        (Guid owner, Guid ascentId) = await AscentAsync();
        for (int decision = 0; decision < 3; decision++)
        {
            (await ModerateAsync(decision % 2 == 0 ? HideRoute : RestoreRoute, Body("Ascent", ascentId))).EnsureSuccessStatusCode();
        }

        CursorPage<NotificationResponse> first = await NotificationsOfAsync(owner, "size=2");
        CursorPage<NotificationResponse> second = await NotificationsOfAsync(owner, $"size=2&cursor={first.NextCursor}");

        first.Items.Should().HaveCount(2);
        second.Items.Should().ContainSingle();
        second.NextCursor.Should().BeNull();
        first.Items.Concat(second.Items).Select(item => item.Id).Should().BeInDescendingOrder().And.OnlyHaveUniqueItems();
        (await NotificationsOfAsync(Guid.CreateVersion7())).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Notifications_WithAnInvalidCursor_Returns400()
    {
        using HttpClient client = factory.CreateAuthenticatedClient(Guid.CreateVersion7());

        HttpResponseMessage response = await client.GetAsync(new Uri($"{NotificationsRoute}?cursor=nope", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Export_IncludesFiledReportsAndReceivedDecisions()
    {
        (Guid owner, Guid ascentId) = await AscentAsync();
        Guid reporter = Guid.CreateVersion7();
        Guid reportId = await FileAsync(reporter, new { targetType = "Ascent", targetId = ascentId, reason = "Spam" });
        (await ModerateAsync(HideRoute, Body("Ascent", ascentId, reportId))).EnsureSuccessStatusCode();

        SocialExportResponse reporterExport = await ExportAsync(reporter);
        SocialExportResponse ownerExport = await ExportAsync(owner);

        reporterExport.Reports.Should().ContainSingle(report => report.ReportId == reportId && report.Resolution == "ActionTaken");
        ownerExport.Reports.Should().BeEmpty();
        ownerExport.ModerationDecisions.Should().ContainSingle();
        JsonSerializer.Serialize(ownerExport).Should().NotContain(reporter.ToString());
    }

    [Fact]
    public async Task UserDeleted_ForgetsTheReporterAndRemovesTheNotifications()
    {
        (Guid owner, Guid ascentId) = await AscentAsync();
        Guid reporter = Guid.CreateVersion7();
        Guid reportId = await FileAsync(reporter, new { targetType = "Ascent", targetId = ascentId, reason = "Spam" });
        (await ModerateAsync(HideRoute, Body("Ascent", ascentId, reportId))).EnsureSuccessStatusCode();

        await factory.PublishUserDeletedAsync(Deleted(reporter));
        await factory.PublishUserDeletedAsync(Deleted(owner));
        await factory.WaitForTombstoneAsync(reporter);
        await factory.WaitForTombstoneAsync(owner);

        (await factory.ReadReportAsync(reportId))!.ReporterId.Should().BeNull();
        (await factory.CountNotificationsAsync(owner)).Should().Be(0);
    }

    [Fact]
    public async Task RetentionSweep_AnonymizesNotifiersResolvedLongAgo()
    {
        using HttpClient anonymous = factory.CreateClient();
        HttpResponseMessage submitted = await anonymous.PostAsJsonAsync("/api/social/notices", new
        {
            name = "Carla", email = "carla@example.com", contentUrl = "https://peaker.io/es",
            reason = "Spam", explanation = "Spam", goodFaith = true
        });
        Guid reference = (await submitted.Content.ReadFromJsonAsync<NoticeReceivedResponse>())!.Reference;
        using HttpClient admin = factory.CreateAdminClient(_adminId);
        await admin.PostAsync(new Uri($"/api/admin/social/reports/{reference}/dismiss", UriKind.Relative), null);
        await factory.ExecuteSqlAsync($"UPDATE reports SET resolved_at_utc = now() - interval '200 days' WHERE id = '{reference}'");

        await factory.SendAsync(new AnonymizeExpiredNotifiersCommand(DateTime.UtcNow.AddDays(-183)));
        Report report = (await factory.ReadReportAsync(reference))!;

        report.Should().BeEquivalentTo(new { NotifierName = (string?)null, NotifierEmail = (string?)null, Reason = ReportReason.Spam });
    }

    private static object Body(string targetType, Guid targetId, Guid? reportId = null) =>
        new { targetType, targetId, reason = "HateSpeech", statement = "Incumple las condiciones de uso.", reportId };

    private static Uri SummaryRoute(Guid userId) => new($"/api/social/users/{userId}/summary", UriKind.Relative);

    private static UserDeleted Deleted(Guid userId) => new()
    {
        MessageId = Guid.CreateVersion7(),
        OccurredAtUtc = DateTime.UtcNow,
        UserId = userId
    };

    private async Task<HttpResponseMessage> ModerateAsync(string route, object body)
    {
        using HttpClient admin = factory.CreateAdminClient(_adminId);

        return await admin.PostAsJsonAsync(route, body);
    }

    private async Task<Guid> FileAsync(Guid reporter, object body)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(reporter);
        HttpResponseMessage response = await client.PostAsJsonAsync("/api/social/reports", body);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<ReportFiledResponse>())!.ReportId;
    }

    private async Task<CursorPage<NotificationResponse>> NotificationsOfAsync(Guid userId, string? query = null)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(userId);

        return (await client.GetFromJsonAsync<CursorPage<NotificationResponse>>(
            new Uri($"{NotificationsRoute}{(query is null ? string.Empty : "?" + query)}", UriKind.Relative)))!;
    }

    private async Task<SocialExportResponse> ExportAsync(Guid userId)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(userId);

        return (await client.GetFromJsonAsync<SocialExportResponse>(new Uri("/api/social/me/export", UriKind.Relative)))!;
    }

    private async Task<Guid> ProfileAsync()
    {
        Guid userId = Guid.CreateVersion7();
        await factory.SeedProfileAsync(userId, ProfileVisibility.Public);

        return userId;
    }

    private async Task<(Guid Owner, Guid AscentId)> AscentAsync()
    {
        Guid owner = await ProfileAsync();
        Guid ascentId = Guid.CreateVersion7();
        await factory.PublishAsync(FeedEvents.Registered(ascentId, owner, "Public", Base));
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.RegisteredAtUtc is not null);

        return (owner, ascentId);
    }

    private async Task<Guid> AcceptedFollowerAsync(Guid owner)
    {
        Guid follower = await ProfileAsync();
        using HttpClient followerClient = factory.CreateAuthenticatedClient(follower);
        (await followerClient.PostAsJsonAsync("/api/social/follows", new { userId = owner })).EnsureSuccessStatusCode();

        return follower;
    }
}
