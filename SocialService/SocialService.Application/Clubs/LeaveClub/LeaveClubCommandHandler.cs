using Common.Application.Messaging;
using Common.Domain.Results;

namespace SocialService.Application.Clubs.LeaveClub;

internal sealed class LeaveClubCommandHandler(ClubChangeRunner runner) : ICommandHandler<LeaveClubCommand>
{
    public Task<Result> Handle(LeaveClubCommand command, CancellationToken cancellationToken) =>
        runner.RunAsync(command.ClubId, command.ActorId, club => club.Leave(command.ActorId), cancellationToken);
}
