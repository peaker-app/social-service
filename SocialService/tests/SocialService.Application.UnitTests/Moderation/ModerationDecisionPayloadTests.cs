using System.Text.Json;
using FluentAssertions;
using SocialService.Application.Moderation.ModerateContent;
using SocialService.Domain.Moderation;
using Xunit;

namespace SocialService.Application.UnitTests.Moderation;

public sealed class ModerationDecisionPayloadTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void From_WithoutReport_IsAnOwnInitiativeDecision()
    {
        ModerationDecisionPayload payload = ModerationDecisionPayload.From(Action(), null, null);

        payload.Origin.Should().Be(DecisionOrigin.OwnInitiative);
    }

    [Fact]
    public void From_AUserReport_NamesTheOriginButNeverTheReporter()
    {
        Guid reporter = Guid.CreateVersion7();
        Report report = Report.FromUser(new UserReportDraft(
            reporter, new ModerationTarget(ModerationTargetType.Ascent, Guid.CreateVersion7()), Guid.CreateVersion7(),
            ReportReason.Spam, null)).Value;

        string json = ModerationDecisionPayload.From(Action(), null, report).ToJson();

        json.Should().Contain("\"origin\":\"UserReport\"").And.NotContain(reporter.ToString());
    }

    [Fact]
    public void From_ANotice_IsAnExternalNoticeDecisionWithTheStatement()
    {
        Report notice = Report.FromNotice(new NoticeDraft(
            "Ana", "ana@example.com", "https://peaker.io", ReportReason.IllegalContent, "Ilícito", null));
        Guid ascentId = Guid.CreateVersion7();

        using JsonDocument json = JsonDocument.Parse(ModerationDecisionPayload.From(Action(), ascentId, notice).ToJson());

        json.RootElement.GetProperty("origin").GetString().Should().Be("ExternalNotice");
        json.RootElement.GetProperty("statement").GetString().Should().Be("Explicación");
        json.RootElement.GetProperty("ascentId").GetGuid().Should().Be(ascentId);
        json.RootElement.GetRawText().Should().NotContain("ana@example.com");
    }

    private static ModerationAction Action() =>
        ModerationAction.Record(
            ModerationActionType.Hide,
            new ModerationActionDraft(
                new ModerationTarget(ModerationTargetType.Photo, Guid.CreateVersion7()),
                Guid.CreateVersion7(),
                ReportReason.IllegalContent,
                "Explicación",
                Guid.CreateVersion7(),
                null,
                Now)).Value;
}
