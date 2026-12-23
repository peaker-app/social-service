namespace SocialService.Application.Moderation.ListReports;

public sealed record ReportNotifierResponse(string? Name, string? Email, string? ContentUrl, string? Locale);
