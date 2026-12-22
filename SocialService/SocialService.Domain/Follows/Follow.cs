using Common.Domain.Abstractions;
using Common.Domain.Results;
using SocialService.Domain.Follows.Events;

namespace SocialService.Domain.Follows;

public sealed class Follow : AggregateRoot
{
    public const int MaxPendingRequestsSent = 50;

    private Follow()
    {
    }

    private Follow(Guid id, FollowDraft draft) : base(id)
    {
        FollowerId = draft.FollowerId;
        FolloweeId = draft.Followee.Id;
        RequestedAtUtc = draft.RequestedAtUtc;
        Status = FollowStatus.Pending;
    }

    public Guid FollowerId { get; private set; }

    public Guid FolloweeId { get; private set; }

    public FollowStatus Status { get; private set; }

    public DateTime RequestedAtUtc { get; private set; }

    public DateTime? AcceptedAtUtc { get; private set; }

    public bool IsAccepted => Status is FollowStatus.Accepted;

    public bool IsPending => Status is FollowStatus.Pending;

    public static Result<Follow> Request(FollowDraft draft)
    {
        if (draft.FollowerId == draft.Followee.Id)
        {
            return Result.Failure<Follow>(FollowErrors.SelfFollow);
        }

        Follow follow = new(Guid.CreateVersion7(), draft);

        if (draft.Followee.IsPublic)
        {
            follow.Accept(draft.RequestedAtUtc);
        }

        return follow;
    }

    public void Accept(DateTime acceptedAtUtc)
    {
        if (IsAccepted)
        {
            return;
        }

        Status = FollowStatus.Accepted;
        AcceptedAtUtc = acceptedAtUtc;
        Raise(new FollowAcceptedDomainEvent(FollowerId, FolloweeId));
    }
}
