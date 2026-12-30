namespace SocialService.Domain.Moderation;

public sealed record UserReportDraft(
    Guid ReporterId,
    ModerationTarget Target,
    Guid TargetOwnerId,
    ReportReason Reason,
    string? Details);
