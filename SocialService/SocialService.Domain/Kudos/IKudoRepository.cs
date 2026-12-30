namespace SocialService.Domain.Kudos;

public interface IKudoRepository
{
    Task<bool> AddIfMissingAsync(Kudo kudo, CancellationToken cancellationToken);

    Task<Kudo?> GetAsync(Guid ascentId, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Kudo>> ListForAscentAsync(Guid ascentId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Kudo>> ListGivenByAsync(Guid userId, CancellationToken cancellationToken);

    void Remove(Kudo kudo);
}
