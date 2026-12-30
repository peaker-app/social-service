using SocialService.Domain.Moderation;

namespace SocialService.Infrastructure.Mail;

public sealed record NoticeMail(
    NoticeMailKind Kind,
    string RecipientEmail,
    string RecipientName,
    string? Locale,
    Guid Reference,
    ReportReason Reason,
    string ContentUrl)
{
    public static NoticeMail? For(Report report, NoticeMailKind kind) =>
        report is { NotifierEmail: { } email, NotifierName: { } name, ContentUrl: { } url }
            ? new NoticeMail(kind, email, name, report.NotifierLocale, report.Id, report.Reason, url)
            : null;
}
