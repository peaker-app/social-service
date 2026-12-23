using System.Net;
using System.Net.Http.Json;
using Common.Application.Pagination;
using FluentAssertions;
using SocialService.Application.Moderation.FileReport;
using SocialService.Application.Moderation.ListReports;
using SocialService.Application.Moderation.SubmitNotice;
using SocialService.Domain.Moderation;
using SocialService.Domain.Profiles;
using SocialService.Infrastructure.Mail;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class ReportEndpointsTests(SocialServiceApiFactory factory)
{
    private const string ReportsRoute = "/api/social/reports";
    private const string NoticesRoute = "/api/social/notices";
    private const string QueueRoute = "/api/admin/social/reports";

    private static readonly DateTime Base = new(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task File_OnAVisibleAscent_Returns202AndOpensTheReport()
    {
        (Guid owner, Guid ascentId) = await AscentAsync("Public");
        Guid reporter = Guid.CreateVersion7();

        HttpResponseMessage response = await FileAsync(reporter, new { targetType = "Ascent", targetId = ascentId, reason = "Spam", details = "Publicidad" });
        ReportFiledResponse filed = (await response.Content.ReadFromJsonAsync<ReportFiledResponse>())!;
        Report? report = await factory.ReadReportAsync(filed.ReportId);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        report.Should().BeEquivalentTo(new
        {
            ReporterId = (Guid?)reporter,
            TargetOwnerId = (Guid?)owner,
            Status = ReportStatus.Open,
            Reason = ReportReason.Spam,
            Details = "Publicidad"
        });
    }

    [Fact]
    public async Task File_OnAPhoto_KeepsItsAscent()
    {
        (_, Guid ascentId) = await AscentAsync("Public");
        Guid photoId = Guid.CreateVersion7();

        HttpResponseMessage response = await FileAsync(
            Guid.CreateVersion7(), new { targetType = "Photo", targetId = photoId, ascentId, reason = "PersonalData" });
        ReportFiledResponse filed = (await response.Content.ReadFromJsonAsync<ReportFiledResponse>())!;

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await factory.ReadReportAsync(filed.ReportId))!.TargetAscentId.Should().Be(ascentId);
    }

    [Fact]
    public async Task File_OnWhatTheReporterCannotSee_Returns404()
    {
        (_, Guid ascentId) = await AscentAsync("Private");

        HttpResponseMessage response = await FileAsync(Guid.CreateVersion7(), new { targetType = "Ascent", targetId = ascentId, reason = "Spam" });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ReadProblemTitleAsync(response)).Should().Be("Report.TargetNotFound");
    }

    [Fact]
    public async Task File_OnAProfileThatBlockedTheReporter_Returns404()
    {
        Guid owner = await ProfileAsync();
        Guid reporter = await ProfileAsync();
        using HttpClient ownerClient = factory.CreateAuthenticatedClient(owner);
        (await ownerClient.PostAsJsonAsync("/api/social/blocks", new { userId = reporter })).EnsureSuccessStatusCode();

        HttpResponseMessage response = await FileAsync(reporter, new { targetType = "Profile", targetId = owner, reason = "Harassment" });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task File_Twice_Returns409()
    {
        Guid target = await ProfileAsync();
        Guid reporter = Guid.CreateVersion7();
        object body = new { targetType = "Profile", targetId = target, reason = "Spam" };

        (await FileAsync(reporter, body)).StatusCode.Should().Be(HttpStatusCode.Accepted);
        HttpResponseMessage second = await FileAsync(reporter, body);

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ReadProblemTitleAsync(second)).Should().Be("Report.AlreadyFiled");
    }

    [Fact]
    public async Task File_TheEleventhInAnHour_Returns429()
    {
        Guid reporter = Guid.CreateVersion7();

        for (int filed = 0; filed < Report.MaxPerHour; filed++)
        {
            Guid target = await ProfileAsync();
            (await FileAsync(reporter, new { targetType = "Profile", targetId = target, reason = "Spam" }))
                .StatusCode.Should().Be(HttpStatusCode.Accepted);
        }

        HttpResponseMessage response = await FileAsync(
            reporter, new { targetType = "Profile", targetId = await ProfileAsync(), reason = "Spam" });

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await ReadProblemTitleAsync(response)).Should().Be("Report.RateLimited");
    }

    [Fact]
    public async Task File_OnYourOwnProfile_Returns400()
    {
        Guid me = await ProfileAsync();

        HttpResponseMessage response = await FileAsync(me, new { targetType = "Profile", targetId = me, reason = "Spam" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ReadProblemTitleAsync(response)).Should().Be("Report.OwnContent");
    }

    [Theory]
    [InlineData("Photo", "Spam")]
    [InlineData("Comment", "Spam")]
    [InlineData("Profile", "Rude")]
    public async Task File_WithAnInvalidBody_Returns400(string targetType, string reason)
    {
        HttpResponseMessage response = await FileAsync(
            Guid.CreateVersion7(), new { targetType, targetId = Guid.CreateVersion7(), reason });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task File_Anonymously_Returns401()
    {
        using HttpClient anonymous = factory.CreateClient();

        HttpResponseMessage response = await anonymous.PostAsJsonAsync(ReportsRoute, new { targetType = "Profile" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Submit_AValidNotice_Returns202AndSendsTheAcknowledgement()
    {
        using HttpClient anonymous = factory.CreateClient();

        HttpResponseMessage response = await anonymous.PostAsJsonAsync(NoticesRoute, Notice());
        NoticeReceivedResponse received = (await response.Content.ReadFromJsonAsync<NoticeReceivedResponse>())!;
        NoticeMail? mail = await factory.MailSender.WaitForAsync(received.Reference, NoticeMailKind.Acknowledgement);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        mail.Should().BeEquivalentTo(new
        {
            RecipientEmail = "ana@example.com",
            RecipientName = "Ana Notificante",
            Locale = "en",
            Reason = ReportReason.IntellectualProperty
        });
        (await factory.ReadReportAsync(received.Reference))!.Source.Should().Be(ReportSource.ExternalNotice);
    }

    [Theory]
    [InlineData("name")]
    [InlineData("email")]
    [InlineData("contentUrl")]
    [InlineData("reason")]
    [InlineData("explanation")]
    [InlineData("goodFaith")]
    public async Task Submit_WithoutARequiredField_Returns400ForThatField(string field)
    {
        Dictionary<string, object?> notice = Notice();
        notice[field] = field == "goodFaith" ? false : null;
        using HttpClient anonymous = factory.CreateClient();

        HttpResponseMessage response = await anonymous.PostAsJsonAsync(NoticesRoute, notice);
        string body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain($"\"{field}\"");
    }

    [Fact]
    public async Task Submit_WithANonWebAddress_Returns400()
    {
        Dictionary<string, object?> notice = Notice();
        notice["contentUrl"] = "javascript:alert(1)";
        using HttpClient anonymous = factory.CreateClient();

        HttpResponseMessage response = await anonymous.PostAsJsonAsync(NoticesRoute, notice);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Queue_WithoutTheAdminRole_Returns403()
    {
        using HttpClient member = factory.CreateAuthenticatedClient(Guid.CreateVersion7());

        HttpResponseMessage response = await member.GetAsync(new Uri(QueueRoute, UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Queue_ListsOpenReportsOldestFirst()
    {
        Guid first = await FileProfileReportAsync();
        Guid second = await FileProfileReportAsync();
        using HttpClient admin = factory.CreateAdminClient(Guid.CreateVersion7());

        PagedResult<ReportListItemResponse> queue =
            (await admin.GetFromJsonAsync<PagedResult<ReportListItemResponse>>(new Uri($"{QueueRoute}?status=Open&size=100", UriKind.Relative)))!;
        List<Guid> ids = [.. queue.Items.Select(item => item.Id)];

        ids.Should().Contain([first, second]);
        ids.IndexOf(first).Should().BeLessThan(ids.IndexOf(second));
        queue.Items.Should().OnlyContain(item => item.Status == "Open");
    }

    [Fact]
    public async Task Queue_WithAnUnknownStatus_Returns400()
    {
        using HttpClient admin = factory.CreateAdminClient(Guid.CreateVersion7());

        HttpResponseMessage response = await admin.GetAsync(new Uri($"{QueueRoute}?status=Closed", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Assign_PutsTheReportInReviewWithItsAdmin()
    {
        Guid reportId = await FileProfileReportAsync();
        Guid adminId = Guid.CreateVersion7();
        using HttpClient admin = factory.CreateAdminClient(adminId);

        HttpResponseMessage response = await admin.PostAsync(new Uri($"{QueueRoute}/{reportId}/assign", UriKind.Relative), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await factory.ReadReportAsync(reportId)).Should().BeEquivalentTo(new { Status = ReportStatus.InReview, AssignedTo = (Guid?)adminId });
    }

    [Fact]
    public async Task Assign_AnUnknownReport_Returns404()
    {
        using HttpClient admin = factory.CreateAdminClient(Guid.CreateVersion7());

        HttpResponseMessage response = await admin.PostAsync(
            new Uri($"{QueueRoute}/{Guid.CreateVersion7()}/assign", UriKind.Relative), null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Dismiss_ANotice_ResolvesItAndWritesToTheNotifier()
    {
        using HttpClient anonymous = factory.CreateClient();
        HttpResponseMessage submitted = await anonymous.PostAsJsonAsync(NoticesRoute, Notice());
        Guid reference = (await submitted.Content.ReadFromJsonAsync<NoticeReceivedResponse>())!.Reference;
        using HttpClient admin = factory.CreateAdminClient(Guid.CreateVersion7());

        HttpResponseMessage dismissed = await admin.PostAsync(new Uri($"{QueueRoute}/{reference}/dismiss", UriKind.Relative), null);
        HttpResponseMessage again = await admin.PostAsync(new Uri($"{QueueRoute}/{reference}/dismiss", UriKind.Relative), null);

        dismissed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        again.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await factory.MailSender.WaitForAsync(reference, NoticeMailKind.Dismissed)).Should().NotBeNull();
        (await factory.ReadReportAsync(reference))!.Resolution.Should().Be(ReportResolution.Dismissed);
    }

    private static Dictionary<string, object?> Notice() => new()
    {
        ["name"] = "Ana Notificante",
        ["email"] = "ana@example.com",
        ["contentUrl"] = "https://peaker.io/en/climbers/someone",
        ["reason"] = "IntellectualProperty",
        ["explanation"] = "La foto es mía y no he dado permiso.",
        ["goodFaith"] = true,
        ["locale"] = "en"
    };

    private async Task<Guid> FileProfileReportAsync()
    {
        Guid target = await ProfileAsync();
        HttpResponseMessage response = await FileAsync(
            Guid.CreateVersion7(), new { targetType = "Profile", targetId = target, reason = "Spam" });

        return (await response.Content.ReadFromJsonAsync<ReportFiledResponse>())!.ReportId;
    }

    private async Task<HttpResponseMessage> FileAsync(Guid reporter, object body)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(reporter);

        return await client.PostAsJsonAsync(ReportsRoute, body);
    }

    private async Task<Guid> ProfileAsync()
    {
        Guid userId = Guid.CreateVersion7();
        await factory.SeedProfileAsync(userId, ProfileVisibility.Public);

        return userId;
    }

    private async Task<(Guid Owner, Guid AscentId)> AscentAsync(string visibility)
    {
        Guid owner = await ProfileAsync();
        Guid ascentId = Guid.CreateVersion7();
        await factory.PublishAsync(FeedEvents.Registered(ascentId, owner, visibility, Base));
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.RegisteredAtUtc is not null);

        return (owner, ascentId);
    }

    private static async Task<string?> ReadProblemTitleAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemTitle>())?.Title;

    private sealed record ProblemTitle(string? Title);
}
