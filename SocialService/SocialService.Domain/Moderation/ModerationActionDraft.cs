namespace SocialService.Domain.Moderation;

public sealed record ModerationActionDraft(
    ModerationTarget Target,
    Guid TargetOwnerId,
    ReportReason Reason,
    string Statement,
    Guid ActorId,
    Guid? ReportId,
    DateTime OccurredAtUtc);
