using SocialService.Domain.Blocks;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs;

internal sealed class ClubBlockGuard(IBlockRepository blockRepository)
{
    public Task<bool> IsShutOutAsync(Club club, Guid userId, CancellationToken cancellationToken) =>
        blockRepository.AnyBlockedByAsync(club.ManagerIds, userId, cancellationToken);
}
