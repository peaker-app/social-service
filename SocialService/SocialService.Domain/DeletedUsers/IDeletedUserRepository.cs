namespace SocialService.Domain.DeletedUsers;

public interface IDeletedUserRepository
{
    Task<DeletedUser?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken);

    void Add(DeletedUser deletedUser);
}
