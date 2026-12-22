using Microsoft.EntityFrameworkCore;
using SocialService.Domain.DeletedUsers;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class DeletedUserRepository(SocialDbContext context) : IDeletedUserRepository
{
    public Task<DeletedUser?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
        context.DeletedUsers.FirstOrDefaultAsync(deletedUser => deletedUser.Id == userId, cancellationToken);

    public void Add(DeletedUser deletedUser) => context.DeletedUsers.Add(deletedUser);
}
