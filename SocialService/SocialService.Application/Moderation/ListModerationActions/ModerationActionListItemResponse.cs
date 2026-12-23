namespace SocialService.Application.Moderation.ListModerationActions;

public sealed record ModerationActionListItemResponse(
    Guid Id,
    string Action,
    string TargetType,
    Guid TargetId,
    Guid TargetOwnerId,
    string Reason,
    string Statement,
    Guid ActorId,
    Guid? ReportId,
    DateTime OccurredAtUtc);
