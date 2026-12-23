namespace SocialService.Domain.Moderation;

public sealed record NoticeDraft(
    string NotifierName,
    string NotifierEmail,
    string ContentUrl,
    ReportReason Reason,
    string Explanation,
    string? Locale);
