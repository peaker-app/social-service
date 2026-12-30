using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Moderation;

namespace SocialService.Application.Moderation.DismissReport;

internal sealed class DismissReportCommandHandler(
    IReportRepository reportRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<DismissReportCommand>
{
    public async Task<Result> Handle(DismissReportCommand command, CancellationToken cancellationToken)
    {
        Report? report = await reportRepository.GetAsync(command.ReportId, cancellationToken);

        if (report is null)
        {
            return Result.Failure(ModerationErrors.ReportNotFound);
        }

        Result dismissed = report.Dismiss(command.AdminId, dateTimeProvider.UtcNow);

        if (dismissed.IsSuccess)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return dismissed;
    }
}
