namespace SocialService.Application.Moderation.FileReport;

public sealed record ReportInput(string? TargetType, Guid TargetId, Guid? AscentId, string? Reason, string? Details);
