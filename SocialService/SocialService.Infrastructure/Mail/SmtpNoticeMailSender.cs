using Microsoft.Extensions.Options;
using MimeKit;

namespace SocialService.Infrastructure.Mail;

internal sealed class SmtpNoticeMailSender(IOptions<ModerationMailOptions> mailOptions, SmtpMailer mailer)
    : INoticeMailSender
{
    public async Task SendAsync(NoticeMail mail, CancellationToken cancellationToken)
    {
        using MimeMessage message = ToMimeMessage(mail, mailOptions.Value);

        await mailer.DeliverAsync(message, cancellationToken);
    }

    private static MimeMessage ToMimeMessage(NoticeMail mail, ModerationMailOptions options)
    {
        NoticeMailContent content = NoticeMailContent.For(mail);

        MimeMessage message = new() { Subject = content.Subject };
        message.From.Add(new MailboxAddress(options.FromName, options.FromAddress));
        message.To.Add(new MailboxAddress(mail.RecipientName, mail.RecipientEmail));

        if (!string.IsNullOrWhiteSpace(options.ReplyToAddress) && MailboxAddress.TryParse(options.ReplyToAddress, out MailboxAddress? replyTo))
        {
            message.ReplyTo.Add(replyTo);
        }

        message.Body = new BodyBuilder { HtmlBody = content.Html, TextBody = content.Text }.ToMessageBody();

        return message;
    }
}
