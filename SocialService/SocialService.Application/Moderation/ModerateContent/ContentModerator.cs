using Common.Application.Abstractions;
using Common.Domain.Results;
using SocialService.Domain.Moderation;
using SocialService.Domain.Notifications;
using SocialService.Domain.Common;

namespace SocialService.Application.Moderation.ModerateContent;

internal sealed class ContentModerator(
    IReportRepository reportRepository,
    ModerationTargetResolver targetResolver,
    IModerationActionRepository actionRepository,
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider)
{
    public async Task<Result<ModerationDecisionResponse>> ExecuteAsync(ModerationOrder order, CancellationToken cancellationToken)
    {
        Result<Report?> report = await FindOpenReportAsync(order.Request.ReportId, cancellationToken);

        if (report.IsFailure)
        {
            return Result.Failure<ModerationDecisionResponse>(report.Error);
        }

        Result<ModeratedContent> content =
            await targetResolver.ResolveAsync(ToTarget(order.Request, report.Value), cancellationToken);

        return content.IsFailure
            ? Result.Failure<ModerationDecisionResponse>(content.Error)
            : await DecideAsync(order, content.Value, report.Value, cancellationToken);
    }

    private async Task<Result<ModerationDecisionResponse>> DecideAsync(
        ModerationOrder order,
        ModeratedContent content,
        Report? report,
        CancellationToken cancellationToken)
    {
        ModerationActionDraft draft = ToDraft(order, content, report);
        Result<ModerationAction> action = ModerationAction.Record(order.Action, draft);
        Result resolved = action.IsFailure || report is null ? action : report.ResolveWithAction(draft);

        if (resolved.IsFailure)
        {
            return Result.Failure<ModerationDecisionResponse>(resolved.Error);
        }

        content.Apply(order.Action);
        await PersistAsync(action.Value, content, report, cancellationToken);

        return ToResponse(action.Value);
    }

    private async Task PersistAsync(
        ModerationAction action,
        ModeratedContent content,
        Report? report,
        CancellationToken cancellationToken)
    {
        string payload = ModerationDecisionPayload.From(action, content.Target.AscentId, report).ToJson();

        actionRepository.Add(action);
        notificationRepository.Add(Notification.ModerationDecision(content.OwnerId, action.Id, payload));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Result<Report?>> FindOpenReportAsync(Guid? reportId, CancellationToken cancellationToken)
    {
        if (reportId is not { } id)
        {
            return Result.Success<Report?>(null);
        }

        Report? report = await reportRepository.GetAsync(id, cancellationToken);

        return report switch
        {
            null => Result.Failure<Report?>(ModerationErrors.ReportNotFound),
            { IsResolved: true } => Result.Failure<Report?>(ModerationErrors.ReportResolved),
            _ => Result.Success<Report?>(report)
        };
    }

    private ModerationActionDraft ToDraft(ModerationOrder order, ModeratedContent content, Report? report)
    {
        ReportReason reason = EnumCatalog.Parse<ReportReason>(order.Request.Reason);

        return new ModerationActionDraft(
            content.Target, content.OwnerId, reason, order.Request.Statement ?? string.Empty,
            order.ActorId, report?.Id, dateTimeProvider.UtcNow);
    }

    private static ModerationTarget ToTarget(ModerationRequest request, Report? report)
    {
        ModerationTargetType type = EnumCatalog.Parse<ModerationTargetType>(request.TargetType);
        Guid? ascentId = type is ModerationTargetType.Photo ? request.AscentId ?? report?.TargetAscentId : null;

        return new ModerationTarget(type, request.TargetId, ascentId);
    }

    private static ModerationDecisionResponse ToResponse(ModerationAction action) =>
        new(
            action.Id,
            action.Action.ToString(),
            action.TargetType.ToString(),
            action.TargetId,
            action.TargetOwnerId,
            action.Reason.ToString(),
            action.Statement,
            action.ReportId,
            action.OccurredAtUtc);
}
