using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Application.Users;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs.CreateClub;

internal sealed class CreateClubCommandHandler(
    ActiveAccountGuard accountGuard,
    IClubRepository clubRepository,
    ClubNameGuard nameGuard,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    IClubAvatarUrlSigner urlSigner) : ICommandHandler<CreateClubCommand, ClubDetailResponse>
{
    public async Task<Result<ClubDetailResponse>> Handle(CreateClubCommand command, CancellationToken cancellationToken)
    {
        Result active = await accountGuard.EnsureActiveAsync(command.CreatorId, cancellationToken);
        Result<Club> club = active.IsSuccess
            ? Club.Create(command.Input.ToDraft(), command.CreatorId, dateTimeProvider.UtcNow)
            : Result.Failure<Club>(active.Error);

        if (club.IsFailure)
        {
            return Result.Failure<ClubDetailResponse>(club.Error);
        }

        Result allowed = await EnsureAllowedAsync(club.Value, cancellationToken);

        if (allowed.IsFailure)
        {
            return Result.Failure<ClubDetailResponse>(allowed.Error);
        }

        clubRepository.Add(club.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return club.Value.ToDetail(command.CreatorId, ClubStats.None, urlSigner);
    }

    private async Task<Result> EnsureAllowedAsync(Club club, CancellationToken cancellationToken)
    {
        int created = await clubRepository.CountCreatedByAsync(club.CreatedByUserId, cancellationToken);

        return created >= Club.MaxCreatedPerUser
            ? Result.Failure(ClubErrors.OwnedLimitReached)
            : await nameGuard.EnsureFreeAsync(club, exceptClubId: null, cancellationToken);
    }
}
