using Common.Application.Abstractions;
using SocialService.Domain.Moderation;
using SocialService.Domain.Moderation.Events;
using SocialService.Infrastructure.Mail;

namespace SocialService.Infrastructure.Messaging;

internal sealed class NoticeResolvedDomainEventHandler(IReportRepository reportRepository, INoticeMailSender mailSender)
    : IDomainEventHandler<NoticeResolvedDomainEvent>
{
    public async Task Handle(
        NoticeResolvedDomainEvent domainEvent,
        DomainEventContext context,
        CancellationToken cancellationToken)
    {
        Report? report = await reportRepository.GetAsync(domainEvent.ReportId, cancellationToken);
        NoticeMailKind kind = report?.Resolution is ReportResolution.Dismissed
            ? NoticeMailKind.Dismissed
            : NoticeMailKind.ActionTaken;

        if (report is not null && NoticeMail.For(report, kind) is { } mail)
        {
            await mailSender.SendAsync(mail, cancellationToken);
        }
    }
}
