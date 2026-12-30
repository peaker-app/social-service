using Common.Application.Messaging;
using Common.Domain.Results;

namespace SocialService.Application.Clubs.DeclineClubInvitation;

internal sealed class DeclineClubInvitationCommandHandler(ClubChangeRunner runner) : ICommandHandler<DeclineClubInvitationCommand>
{
    public Task<Result> Handle(DeclineClubInvitationCommand command, CancellationToken cancellationToken) =>
        runner.RunAsync(command.ClubId, command.ActorId, club => club.DeclineInvitation(command.ActorId), cancellationToken);
}
