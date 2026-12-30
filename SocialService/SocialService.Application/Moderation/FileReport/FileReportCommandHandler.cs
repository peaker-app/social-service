using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Moderation.Access;
using SocialService.Application.Users;
using SocialService.Domain.Moderation;
using SocialService.Domain.Common;

namespace SocialService.Application.Moderation.FileReport;

internal sealed class FileReportCommandHandler(
    ActiveAccountGuard accountGuard,
    ReportTargetAccess targetAccess,
    IReportRepository reportRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<FileReportCommand, ReportFiledResponse>
{
    private static readonly TimeSpan RateWindow = TimeSpan.FromHours(1);

    public async Task<Result<ReportFiledResponse>> Handle(FileReportCommand command, CancellationToken cancellationToken)
    {
        Result active = await accountGuard.EnsureActiveAsync(command.ReporterId, cancellationToken);

        if (active.IsFailure)
        {
            return Result.Failure<ReportFiledResponse>(active.Error);
        }

        ModerationTarget target = ToTarget(command.Input);
        Result<Guid> owner = await targetAccess.ResolveOwnerAsync(target, command.ReporterId, cancellationToken);

        if (owner.IsFailure)
        {
            return Result.Failure<ReportFiledResponse>(owner.Error);
        }

        Result allowed = await EnsureCanFileAsync(command.ReporterId, target, cancellationToken);

        return allowed.IsFailure
            ? Result.Failure<ReportFiledResponse>(allowed.Error)
            : await FileAsync(command, target, owner.Value, cancellationToken);
    }

    private async Task<Result> EnsureCanFileAsync(Guid reporterId, ModerationTarget target, CancellationToken cancellationToken)
    {
        if (await reportRepository.ExistsAsync(reporterId, target, cancellationToken))
        {
            return Result.Failure(ReportErrors.AlreadyFiled);
        }

        DateTime since = dateTimeProvider.UtcNow - RateWindow;

        return await reportRepository.CountFiledSinceAsync(reporterId, since, cancellationToken) >= Report.MaxPerHour
            ? Result.Failure(ReportErrors.RateLimited)
            : Result.Success();
    }

    private async Task<Result<ReportFiledResponse>> FileAsync(
        FileReportCommand command,
        ModerationTarget target,
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        ReportReason reason = EnumCatalog.Parse<ReportReason>(command.Input.Reason);
        Result<Report> report = Report.FromUser(
            new UserReportDraft(command.ReporterId, target, ownerId, reason, command.Input.Details));

        if (report.IsFailure)
        {
            return Result.Failure<ReportFiledResponse>(report.Error);
        }

        reportRepository.Add(report.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ReportFiledResponse(report.Value.Id);
    }

    private static ModerationTarget ToTarget(ReportInput input)
    {
        ModerationTargetType type = EnumCatalog.Parse<ModerationTargetType>(input.TargetType);

        return new ModerationTarget(type, input.TargetId, type is ModerationTargetType.Photo ? input.AscentId : null);
    }
}
