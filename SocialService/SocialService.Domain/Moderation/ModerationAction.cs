using Common.Domain.Abstractions;
using Common.Domain.Results;
using SocialService.Domain.Moderation.Events;

namespace SocialService.Domain.Moderation;

public sealed class ModerationAction : AggregateRoot
{
    public const int MaxStatementLength = 2000;

    private ModerationAction()
    {
    }

    private ModerationAction(Guid id, ModerationActionType action, ModerationActionDraft draft) : base(id)
    {
        Action = action;
        TargetType = draft.Target.Type;
        TargetId = draft.Target.Id;
        TargetOwnerId = draft.TargetOwnerId;
        Reason = draft.Reason;
        Statement = draft.Statement.Trim();
        ActorId = draft.ActorId;
        ReportId = draft.ReportId;
        OccurredAtUtc = draft.OccurredAtUtc;
    }

    public ModerationActionType Action { get; private set; }

    public ModerationTargetType TargetType { get; private set; }

    public Guid TargetId { get; private set; }

    public Guid TargetOwnerId { get; private set; }

    public ReportReason Reason { get; private set; }

    public string Statement { get; private set; } = string.Empty;

    public Guid ActorId { get; private set; }

    public Guid? ReportId { get; private set; }

    public DateTime OccurredAtUtc { get; private set; }

    public static Result<ModerationAction> Record(ModerationActionType action, ModerationActionDraft draft)
    {
        if (string.IsNullOrWhiteSpace(draft.Statement))
        {
            return Result.Failure<ModerationAction>(ModerationErrors.StatementRequired);
        }

        if (draft.Statement.Trim().Length > MaxStatementLength)
        {
            return Result.Failure<ModerationAction>(ModerationErrors.StatementTooLong);
        }

        ModerationAction recorded = new(Guid.CreateVersion7(), action, draft);
        recorded.Raise(new ContentModeratedDomainEvent(
            recorded.Id, action, recorded.TargetType, recorded.TargetId, recorded.TargetOwnerId));

        return recorded;
    }
}
