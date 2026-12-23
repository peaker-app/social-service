using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs.AcceptClubInvitation;

internal sealed class AcceptClubInvitationCommandHandler(ClubChangeRunner runner, ClubBlockGuard blockGuard)
    : ICommandHandler<AcceptClubInvitationCommand>
{
    public async Task<Result> Handle(AcceptClubInvitationCommand command, CancellationToken cancellationToken)
    {
        Result<Club> club = await runner.FindVisibleAsync(command.ClubId, command.ActorId, cancellationToken);

        if (club.IsFailure)
        {
            return club;
        }

        Result accepted = await blockGuard.IsShutOutAsync(club.Value, command.ActorId, cancellationToken)
            ? Result.Failure(ClubErrors.JoinNotAllowed)
            : club.Value.AcceptInvitation(command.ActorId, runner.Now);

        if (accepted.IsSuccess)
        {
            await runner.SaveAsync(cancellationToken);
        }

        return accepted;
    }
}
