namespace SocialService.Domain.Blocks;

public interface IBlockRepository
{
    Task<Block?> GetAsync(Guid blockerId, Guid blockedId, CancellationToken cancellationToken);

    Task<bool> ExistsBetweenAsync(Guid firstUserId, Guid secondUserId, CancellationToken cancellationToken);

    Task<bool> AnyBlockedByAsync(IReadOnlyCollection<Guid> blockerIds, Guid blockedId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Block>> ListInvolvingAsync(Guid userId, CancellationToken cancellationToken);

    void Add(Block block);

    void Remove(Block block);
}
