namespace SocialService.Application.Moderation.ModerateContent;

public sealed record ModerationRequest(
    string? TargetType,
    Guid TargetId,
    Guid? AscentId,
    string? Reason,
    string? Statement,
    Guid? ReportId);
