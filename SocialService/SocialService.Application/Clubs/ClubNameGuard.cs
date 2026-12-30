using Common.Domain.Results;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs;

internal sealed class ClubNameGuard(IClubRepository clubRepository)
{
    public async Task<Result> EnsureFreeAsync(Club club, Guid? exceptClubId, CancellationToken cancellationToken)
    {
        if (await clubRepository.NameTakenAsync(club.Name, exceptClubId, cancellationToken))
        {
            return Result.Failure(ClubErrors.NameTaken);
        }

        return await clubRepository.SlugTakenAsync(club.Slug, exceptClubId, cancellationToken)
            ? Result.Failure(ClubErrors.SlugTaken)
            : Result.Success();
    }
}
