using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Moderation;

namespace SocialService.Application.Moderation.AnonymizeExpiredNotifiers;

internal sealed class AnonymizeExpiredNotifiersCommandHandler(IReportRepository reportRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<AnonymizeExpiredNotifiersCommand, int>
{
    public async Task<Result<int>> Handle(AnonymizeExpiredNotifiersCommand command, CancellationToken cancellationToken)
    {
        IReadOnlyList<Report> expired =
            await reportRepository.ListNotifierDataResolvedBeforeAsync(command.ResolvedBeforeUtc, cancellationToken);

        foreach (Report report in expired)
        {
            report.AnonymizeNotifier();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return expired.Count;
    }
}
