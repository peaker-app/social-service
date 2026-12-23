using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Users;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs.UpdateClub;

internal sealed class UpdateClubCommandHandler(
    ActiveAccountGuard accountGuard,
    IClubRepository clubRepository,
    ClubNameGuard nameGuard,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<UpdateClubCommand>
{
    public async Task<Result> Handle(UpdateClubCommand command, CancellationToken cancellationToken)
    {
        Result active = await accountGuard.EnsureActiveAsync(command.EditorId, cancellationToken);

        if (active.IsFailure)
        {
            return active;
        }

        Club? club = await clubRepository.GetAsync(command.ClubId, cancellationToken);
        Result edited = club is null || !club.IsVisibleTo(command.EditorId)
            ? Result.Failure(ClubErrors.NotFound)
            : club.Edit(command.Input.ToDraft(), command.EditorId, dateTimeProvider.UtcNow);
        Result free = edited.IsSuccess ? await nameGuard.EnsureFreeAsync(club!, club!.Id, cancellationToken) : edited;

        if (free.IsSuccess)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return free;
    }
}
