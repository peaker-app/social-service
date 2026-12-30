using System.Globalization;
using System.Net;

namespace SocialService.Infrastructure.Mail;

internal sealed record NoticeMailContent(string Subject, string Html, string Text)
{
    public static NoticeMailContent For(NoticeMail mail)
    {
        NoticeMailTexts texts = NoticeMailTexts.For(mail.Locale);
        string reference = mail.Reference.ToString("D", CultureInfo.InvariantCulture);
        string greeting = Format(texts.Greeting, mail.RecipientName);
        string body = texts.Bodies[mail.Kind];
        string summary = Format(texts.Summary, mail.ContentUrl, texts.Reasons[mail.Reason], reference);

        return new NoticeMailContent(
            Format(texts.Subjects[mail.Kind], reference),
            BuildHtml([greeting, body, summary, texts.Closing]),
            string.Join(Environment.NewLine + Environment.NewLine, greeting, body, summary, texts.Closing));
    }

    private static string BuildHtml(IEnumerable<string> paragraphs) =>
        string.Concat(paragraphs.Select(paragraph => $"<p>{WebUtility.HtmlEncode(paragraph)}</p>"));

    private static string Format(string template, params object[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values);
}
