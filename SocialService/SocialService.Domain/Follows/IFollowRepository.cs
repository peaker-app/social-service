namespace SocialService.Domain.Follows;

public interface IFollowRepository
{
    Task<Follow?> GetAsync(Guid followerId, Guid followeeId, CancellationToken cancellationToken);

    Task<int> CountPendingSentAsync(Guid followerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Follow>> ListPendingForFolloweeAsync(Guid followeeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Follow>> ListInvolvingAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Follow>> ListBetweenAsync(Guid firstUserId, Guid secondUserId, CancellationToken cancellationToken);

    void Add(Follow follow);

    void Remove(Follow follow);
}
