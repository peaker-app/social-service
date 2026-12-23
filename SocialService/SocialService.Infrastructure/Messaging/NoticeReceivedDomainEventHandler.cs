using Common.Application.Abstractions;
using SocialService.Domain.Moderation;
using SocialService.Domain.Moderation.Events;
using SocialService.Infrastructure.Mail;

namespace SocialService.Infrastructure.Messaging;

internal sealed class NoticeReceivedDomainEventHandler(IReportRepository reportRepository, INoticeMailSender mailSender)
    : IDomainEventHandler<NoticeReceivedDomainEvent>
{
    public async Task Handle(
        NoticeReceivedDomainEvent domainEvent,
        DomainEventContext context,
        CancellationToken cancellationToken)
    {
        Report? report = await reportRepository.GetAsync(domainEvent.ReportId, cancellationToken);

        if (report is not null && NoticeMail.For(report, NoticeMailKind.Acknowledgement) is { } mail)
        {
            await mailSender.SendAsync(mail, cancellationToken);
        }
    }
}
