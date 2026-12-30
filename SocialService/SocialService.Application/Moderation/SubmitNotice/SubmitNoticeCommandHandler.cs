using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Moderation;
using SocialService.Domain.Common;

namespace SocialService.Application.Moderation.SubmitNotice;

internal sealed class SubmitNoticeCommandHandler(IReportRepository reportRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<SubmitNoticeCommand, NoticeReceivedResponse>
{
    public async Task<Result<NoticeReceivedResponse>> Handle(SubmitNoticeCommand command, CancellationToken cancellationToken)
    {
        Report notice = Report.FromNotice(new NoticeDraft(
            command.Name!,
            command.Email!,
            command.ContentUrl!,
            EnumCatalog.Parse<ReportReason>(command.Reason),
            command.Explanation!,
            command.Locale));

        reportRepository.Add(notice);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new NoticeReceivedResponse(notice.Id);
    }
}
