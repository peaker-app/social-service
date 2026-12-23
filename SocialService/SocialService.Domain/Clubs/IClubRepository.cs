namespace SocialService.Domain.Clubs;

public interface IClubRepository
{
    void Add(Club club);

    Task<Club?> GetAsync(Guid clubId, CancellationToken cancellationToken);

    Task<Club?> GetBySlugAsync(string slug, CancellationToken cancellationToken);

    Task<int> CountCreatedByAsync(Guid userId, CancellationToken cancellationToken);

    Task<bool> NameTakenAsync(string name, Guid? exceptClubId, CancellationToken cancellationToken);

    Task<bool> SlugTakenAsync(string slug, Guid? exceptClubId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Club>> ListWithMembershipOfAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlySet<string>> GetKnownAvatarPublicIdsAsync(IReadOnlyCollection<string> publicIds, CancellationToken cancellationToken);

    void Remove(Club club);
}
