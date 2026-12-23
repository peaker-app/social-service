using Common.Application.Abstractions;
using Common.Domain.Results;
using SocialService.Application.Users;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs;

internal sealed class ClubChangeRunner(
    ActiveAccountGuard accountGuard,
    IClubRepository clubRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider)
{
    public DateTime Now => dateTimeProvider.UtcNow;

    public async Task<Result<Club>> FindVisibleAsync(Guid clubId, Guid actorId, CancellationToken cancellationToken)
    {
        Result active = await accountGuard.EnsureActiveAsync(actorId, cancellationToken);

        if (active.IsFailure)
        {
            return Result.Failure<Club>(active.Error);
        }

        Club? club = await clubRepository.GetAsync(clubId, cancellationToken);

        return club is null || !club.IsVisibleTo(actorId) ? Result.Failure<Club>(ClubErrors.NotFound) : club;
    }

    public async Task<Result> RunAsync(Guid clubId, Guid actorId, Func<Club, Result> change, CancellationToken cancellationToken)
    {
        Result<Club> club = await FindVisibleAsync(clubId, actorId, cancellationToken);
        Result changed = club.IsSuccess ? change(club.Value) : club;

        if (changed.IsSuccess)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return changed;
    }

    public Task SaveAsync(CancellationToken cancellationToken) => unitOfWork.SaveChangesAsync(cancellationToken);
}
