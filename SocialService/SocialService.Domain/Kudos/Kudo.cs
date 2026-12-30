using Common.Domain.Abstractions;
using Common.Domain.Results;

namespace SocialService.Domain.Kudos;

public sealed class Kudo : AggregateRoot
{
    private Kudo()
    {
    }

    private Kudo(Guid id, Guid ascentId, Guid userId, DateTime givenAtUtc) : base(id)
    {
        AscentId = ascentId;
        UserId = userId;
        GivenAtUtc = givenAtUtc;
    }

    public Guid AscentId { get; private set; }

    public Guid UserId { get; private set; }

    public DateTime GivenAtUtc { get; private set; }

    public static Result<Kudo> Give(KudoDraft draft) =>
        draft.GiverId == draft.AscentOwnerId
            ? Result.Failure<Kudo>(KudoErrors.OwnAscent)
            : new Kudo(Guid.CreateVersion7(), draft.AscentId, draft.GiverId, draft.GivenAtUtc);
}
