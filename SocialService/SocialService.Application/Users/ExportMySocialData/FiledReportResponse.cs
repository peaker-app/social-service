namespace SocialService.Application.Users.ExportMySocialData;

public sealed record FiledReportResponse(
    Guid ReportId,
    string TargetType,
    Guid TargetId,
    string Reason,
    string? Details,
    string Status,
    string? Resolution,
    DateTime FiledAtUtc);
