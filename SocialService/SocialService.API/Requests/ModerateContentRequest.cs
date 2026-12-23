using SocialService.Application.Moderation.ModerateContent;

namespace SocialService.API.Requests;

public sealed record ModerateContentRequest(
    string? TargetType,
    Guid TargetId,
    Guid? AscentId,
    string? Reason,
    string? Statement,
    Guid? ReportId)
{
    public ModerationRequest ToModerationRequest() => new(TargetType, TargetId, AscentId, Reason, Statement, ReportId);
}
