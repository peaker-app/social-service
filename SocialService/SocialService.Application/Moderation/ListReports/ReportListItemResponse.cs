namespace SocialService.Application.Moderation.ListReports;

public sealed record ReportListItemResponse(
    Guid Id,
    string Source,
    ReportTargetResponse? Target,
    string Reason,
    string? Details,
    ReportNotifierResponse? Notifier,
    string Status,
    string? Resolution,
    Guid? AssignedTo,
    DateTime FiledAtUtc,
    DateTime? ResolvedAtUtc);
