using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Moderation;

namespace SocialService.Application.Moderation.AssignReport;

internal sealed class AssignReportCommandHandler(IReportRepository reportRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<AssignReportCommand>
{
    public async Task<Result> Handle(AssignReportCommand command, CancellationToken cancellationToken)
    {
        Report? report = await reportRepository.GetAsync(command.ReportId, cancellationToken);

        if (report is null)
        {
            return Result.Failure(ModerationErrors.ReportNotFound);
        }

        Result assigned = report.Assign(command.AdminId);

        if (assigned.IsSuccess)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return assigned;
    }
}
