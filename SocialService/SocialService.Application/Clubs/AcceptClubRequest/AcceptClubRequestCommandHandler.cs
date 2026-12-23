using Common.Application.Messaging;
using Common.Domain.Results;

namespace SocialService.Application.Clubs.AcceptClubRequest;

internal sealed class AcceptClubRequestCommandHandler(ClubChangeRunner runner) : ICommandHandler<AcceptClubRequestCommand>
{
    public Task<Result> Handle(AcceptClubRequestCommand command, CancellationToken cancellationToken) =>
        runner.RunAsync(command.ClubId, command.ActorId, club => club.AcceptRequest(command.ActorId, command.UserId, runner.Now), cancellationToken);
}
