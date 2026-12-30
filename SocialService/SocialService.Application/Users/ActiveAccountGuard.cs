using Common.Domain.Results;
using SocialService.Domain.Common;
using SocialService.Domain.DeletedUsers;

namespace SocialService.Application.Users;

internal sealed class ActiveAccountGuard(IDeletedUserRepository deletedUserRepository)
{
    public async Task<Result> EnsureActiveAsync(Guid userId, CancellationToken cancellationToken) =>
        await deletedUserRepository.GetByUserIdAsync(userId, cancellationToken) is null
            ? Result.Success()
            : Result.Failure(SocialErrors.AccountDeleted);
}
