using Common.Domain.Results;
using FluentAssertions;
using SocialService.Domain.Moderation;
using SocialService.Domain.Moderation.Events;
using Xunit;

namespace SocialService.Domain.UnitTests.Moderation;

public sealed class ReportTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);

    private static readonly Guid Admin = Guid.CreateVersion7();

    [Fact]
    public void FromUser_OnSomeoneElsesContent_OpensTheReportWithItsTarget()
    {
        ModerationTarget target = new(ModerationTargetType.Photo, Guid.CreateVersion7(), Guid.CreateVersion7());
        Guid owner = Guid.CreateVersion7();

        Report report = Report.FromUser(new UserReportDraft(Guid.CreateVersion7(), target, owner, ReportReason.Spam, "  spam  ")).Value;

        report.Should().BeEquivalentTo(new
        {
            TargetType = ModerationTargetType.Photo,
            TargetId = target.Id,
            TargetAscentId = target.AscentId,
            TargetOwnerId = owner,
            Source = ReportSource.UserReport,
            Status = ReportStatus.Open,
            Details = "spam"
        });
        report.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void FromUser_OnYourOwnContent_ReturnsOwnContent()
    {
        Guid me = Guid.CreateVersion7();

        Result<Report> report = Report.FromUser(new UserReportDraft(
            me, new ModerationTarget(ModerationTargetType.Profile, me), me, ReportReason.Other, null));

        report.Error.Should().Be(ReportErrors.OwnContent);
    }

    [Fact]
    public void FromUser_WithTooLongDetails_ReturnsDetailsTooLong()
    {
        Result<Report> report = Report.FromUser(new UserReportDraft(
            Guid.CreateVersion7(), ProfileTarget(), Guid.CreateVersion7(), ReportReason.Other,
            new string('x', Report.MaxDetailsLength + 1)));

        report.Error.Should().Be(ReportErrors.DetailsTooLong);
    }

    [Fact]
    public void FromNotice_KeepsTheNotifierAndAnnouncesTheAcknowledgement()
    {
        Report notice = Notice();

        notice.Should().BeEquivalentTo(new
        {
            Source = ReportSource.ExternalNotice,
            NotifierName = "Ana",
            NotifierEmail = "ana@example.com",
            ContentUrl = "https://peaker.io/es/climbers/x",
            TargetType = (ModerationTargetType?)null,
            ReporterId = (Guid?)null
        });
        notice.DomainEvents.Should().ContainSingle().Which.Should().Be(new NoticeReceivedDomainEvent(notice.Id));
    }

    [Fact]
    public void Assign_AnOpenReport_PutsItInReviewWithItsOwner()
    {
        Report report = UserReport();

        report.Assign(Admin).IsSuccess.Should().BeTrue();

        report.Should().BeEquivalentTo(new { Status = ReportStatus.InReview, AssignedTo = Admin });
    }

    [Fact]
    public void Assign_AResolvedReport_ReturnsReportResolved()
    {
        Report report = UserReport();
        report.Dismiss(Admin, Now);

        report.Assign(Admin).Error.Should().Be(ModerationErrors.ReportResolved);
    }

    [Fact]
    public void Dismiss_ANotice_ResolvesItAndAnnouncesTheDecision()
    {
        Report notice = Notice();
        notice.ClearDomainEvents();

        notice.Dismiss(Admin, Now).IsSuccess.Should().BeTrue();

        notice.Should().BeEquivalentTo(new
        {
            Status = ReportStatus.Resolved,
            Resolution = (ReportResolution?)ReportResolution.Dismissed,
            ResolvedAtUtc = (DateTime?)Now,
            AssignedTo = (Guid?)Admin
        });
        notice.DomainEvents.Should().ContainSingle().Which.Should().Be(new NoticeResolvedDomainEvent(notice.Id));
    }

    [Fact]
    public void Dismiss_AUserReport_DoesNotAnnounceAnything()
    {
        Report report = UserReport();

        report.Dismiss(Admin, Now);

        report.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Dismiss_Twice_ReturnsReportResolved()
    {
        Report report = UserReport();
        report.Dismiss(Admin, Now);

        report.Dismiss(Admin, Now).Error.Should().Be(ModerationErrors.ReportResolved);
    }

    [Fact]
    public void ResolveWithAction_OnANotice_BindsTheTargetChosenByTheAdmin()
    {
        Report notice = Notice();
        ModerationActionDraft action = Draft(new ModerationTarget(ModerationTargetType.Ascent, Guid.CreateVersion7()));

        notice.ResolveWithAction(action).IsSuccess.Should().BeTrue();

        notice.Should().BeEquivalentTo(new
        {
            TargetType = (ModerationTargetType?)ModerationTargetType.Ascent,
            TargetId = (Guid?)action.Target.Id,
            TargetOwnerId = (Guid?)action.TargetOwnerId,
            Resolution = (ReportResolution?)ReportResolution.ActionTaken
        });
    }

    [Fact]
    public void ResolveWithAction_OnAnotherTarget_ReturnsTargetMismatch()
    {
        Report report = UserReport();

        Result result = report.ResolveWithAction(Draft(ProfileTarget()));

        result.Error.Should().Be(ModerationErrors.TargetMismatch);
        report.Status.Should().Be(ReportStatus.Open);
    }

    [Fact]
    public void ResolveWithAction_OnAResolvedReport_ReturnsReportResolved()
    {
        Report report = UserReport();
        report.Dismiss(Admin, Now);

        report.ResolveWithAction(Draft(ProfileTarget())).Error.Should().Be(ModerationErrors.ReportResolved);
    }

    [Fact]
    public void AnonymizeNotifier_ForgetsNameAndEmailButKeepsTheReport()
    {
        Report notice = Notice();

        notice.AnonymizeNotifier();

        notice.Should().BeEquivalentTo(new { NotifierName = (string?)null, NotifierEmail = (string?)null, Reason = ReportReason.Harassment });
    }

    [Fact]
    public void ForgetReporter_ClearsTheReporter()
    {
        Report report = UserReport();

        report.ForgetReporter();

        report.ReporterId.Should().BeNull();
    }

    private static ModerationTarget ProfileTarget() => new(ModerationTargetType.Profile, Guid.CreateVersion7());

    private static Report UserReport() =>
        Report.FromUser(new UserReportDraft(
            Guid.CreateVersion7(), new ModerationTarget(ModerationTargetType.Ascent, Guid.CreateVersion7()),
            Guid.CreateVersion7(), ReportReason.Spam, null)).Value;

    private static Report Notice() =>
        Report.FromNotice(new NoticeDraft(
            " Ana ", "ana@example.com", "https://peaker.io/es/climbers/x", ReportReason.Harassment, "Me acosa", "es"));

    private static ModerationActionDraft Draft(ModerationTarget target) =>
        new(target, Guid.CreateVersion7(), ReportReason.Spam, "Motivo", Admin, null, Now);
}
