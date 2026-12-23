namespace SocialService.Infrastructure.Mail;

public interface INoticeMailSender
{
    Task SendAsync(NoticeMail mail, CancellationToken cancellationToken);
}
