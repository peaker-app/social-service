namespace SocialService.Domain.Profiles;

public interface ISocialProfileRepository
{
    Task<SocialProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken);

    void Add(SocialProfile profile);

    void Remove(SocialProfile profile);
}
