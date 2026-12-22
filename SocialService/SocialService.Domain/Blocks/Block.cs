using Common.Domain.Abstractions;
using Common.Domain.Results;

namespace SocialService.Domain.Blocks;

public sealed class Block : AggregateRoot
{
    private Block()
    {
    }

    private Block(Guid id, Guid blockerId, Guid blockedId, DateTime blockedAtUtc) : base(id)
    {
        BlockerId = blockerId;
        BlockedId = blockedId;
        BlockedAtUtc = blockedAtUtc;
    }

    public Guid BlockerId { get; private set; }

    public Guid BlockedId { get; private set; }

    public DateTime BlockedAtUtc { get; private set; }

    public static Result<Block> Create(Guid blockerId, Guid blockedId, DateTime blockedAtUtc) =>
        blockerId == blockedId
            ? Result.Failure<Block>(BlockErrors.Self)
            : new Block(Guid.CreateVersion7(), blockerId, blockedId, blockedAtUtc);
}
