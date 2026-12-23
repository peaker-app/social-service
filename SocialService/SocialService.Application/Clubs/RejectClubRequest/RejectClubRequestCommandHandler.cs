using Common.Application.Messaging;
using Common.Domain.Results;

namespace SocialService.Application.Clubs.RejectClubRequest;

internal sealed class RejectClubRequestCommandHandler(ClubChangeRunner runner) : ICommandHandler<RejectClubRequestCommand>
{
    public Task<Result> Handle(RejectClubRequestCommand command, CancellationToken cancellationToken) =>
        runner.RunAsync(command.ClubId, command.ActorId, club => club.RejectRequest(command.ActorId, command.UserId), cancellationToken);
}
