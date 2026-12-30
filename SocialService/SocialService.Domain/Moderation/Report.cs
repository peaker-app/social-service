using Common.Domain.Abstractions;
using Common.Domain.Results;
using SocialService.Domain.Moderation.Events;

namespace SocialService.Domain.Moderation;

public sealed class Report : AggregateRoot
{
    public const int MaxDetailsLength = 1000;

    public const int MaxExplanationLength = 2000;

    public const int MaxPerHour = 10;

    private Report()
    {
    }

    private Report(Guid id, ReportSource source, ReportReason reason, string? details) : base(id)
    {
        Source = source;
        Reason = reason;
        Details = details;
        Status = ReportStatus.Open;
    }

    public ModerationTargetType? TargetType { get; private set; }

    public Guid? TargetId { get; private set; }

    public Guid? TargetAscentId { get; private set; }

    public Guid? TargetOwnerId { get; private set; }

    public ReportSource Source { get; private set; }

    public Guid? ReporterId { get; private set; }

    public string? NotifierName { get; private set; }

    public string? NotifierEmail { get; private set; }

    public string? NotifierLocale { get; private set; }

    public ReportReason Reason { get; private set; }

    public string? Details { get; private set; }

    public string? ContentUrl { get; private set; }

    public ReportStatus Status { get; private set; }

    public ReportResolution? Resolution { get; private set; }

    public Guid? AssignedTo { get; private set; }

    public DateTime? ResolvedAtUtc { get; private set; }

    public bool IsExternalNotice => Source is ReportSource.ExternalNotice;

    public bool IsResolved => Status is ReportStatus.Resolved;

    public static Result<Report> FromUser(UserReportDraft draft)
    {
        if (draft.ReporterId == draft.TargetOwnerId)
        {
            return Result.Failure<Report>(ReportErrors.OwnContent);
        }

        if (draft.Details?.Length > MaxDetailsLength)
        {
            return Result.Failure<Report>(ReportErrors.DetailsTooLong);
        }

        Report report = new(Guid.CreateVersion7(), ReportSource.UserReport, draft.Reason, NullIfBlank(draft.Details))
        {
            ReporterId = draft.ReporterId
        };
        report.Target(draft.Target, draft.TargetOwnerId);

        return report;
    }

    public static Report FromNotice(NoticeDraft draft)
    {
        Report report = new(Guid.CreateVersion7(), ReportSource.ExternalNotice, draft.Reason, draft.Explanation.Trim())
        {
            NotifierName = draft.NotifierName.Trim(),
            NotifierEmail = draft.NotifierEmail.Trim(),
            NotifierLocale = draft.Locale,
            ContentUrl = draft.ContentUrl.Trim()
        };
        report.Raise(new NoticeReceivedDomainEvent(report.Id));

        return report;
    }

    public Result Assign(Guid adminId)
    {
        if (IsResolved)
        {
            return Result.Failure(ModerationErrors.ReportResolved);
        }

        Status = ReportStatus.InReview;
        AssignedTo = adminId;

        return Result.Success();
    }

    public Result Dismiss(Guid adminId, DateTime resolvedAtUtc) =>
        IsResolved
            ? Result.Failure(ModerationErrors.ReportResolved)
            : Resolve(ReportResolution.Dismissed, adminId, resolvedAtUtc);

    public Result ResolveWithAction(ModerationActionDraft action)
    {
        if (IsResolved)
        {
            return Result.Failure(ModerationErrors.ReportResolved);
        }

        if (TargetType is { } type && TargetId is { } id && !action.Target.Matches(type, id))
        {
            return Result.Failure(ModerationErrors.TargetMismatch);
        }

        Target(action.Target, action.TargetOwnerId);

        return Resolve(ReportResolution.ActionTaken, action.ActorId, action.OccurredAtUtc);
    }

    public void AnonymizeNotifier()
    {
        NotifierName = null;
        NotifierEmail = null;
    }

    public void ForgetReporter() => ReporterId = null;

    private Result Resolve(ReportResolution resolution, Guid adminId, DateTime resolvedAtUtc)
    {
        Status = ReportStatus.Resolved;
        Resolution = resolution;
        AssignedTo ??= adminId;
        ResolvedAtUtc = resolvedAtUtc;

        if (IsExternalNotice)
        {
            Raise(new NoticeResolvedDomainEvent(Id));
        }

        return Result.Success();
    }

    private void Target(ModerationTarget target, Guid ownerId)
    {
        TargetType = target.Type;
        TargetId = target.Id;
        TargetAscentId = target.AscentId ?? TargetAscentId;
        TargetOwnerId = ownerId;
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
