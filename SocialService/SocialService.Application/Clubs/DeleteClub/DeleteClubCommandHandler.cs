using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs.DeleteClub;

internal sealed class DeleteClubCommandHandler(IClubRepository clubRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteClubCommand>
{
    public async Task<Result> Handle(DeleteClubCommand command, CancellationToken cancellationToken)
    {
        Club? club = await clubRepository.GetAsync(command.ClubId, cancellationToken);

        if (club is null || !club.IsOwnedBy(command.RequesterId))
        {
            return Result.Failure(ClubErrors.NotFound);
        }

        club.PrepareRemoval();
        clubRepository.Remove(club);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
