namespace SocialService.Application.Moderation.ListReports;

public sealed record ReportTargetResponse(string Type, Guid Id, Guid? AscentId, Guid? OwnerId);
