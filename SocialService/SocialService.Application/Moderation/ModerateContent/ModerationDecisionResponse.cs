namespace SocialService.Application.Moderation.ModerateContent;

public sealed record ModerationDecisionResponse(
    Guid ActionId,
    string Action,
    string TargetType,
    Guid TargetId,
    Guid OwnerId,
    string Reason,
    string Statement,
    Guid? ReportId,
    DateTime OccurredAtUtc);
