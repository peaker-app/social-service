using Common.Application.Messaging;
using Common.Domain.Results;

namespace SocialService.Application.Clubs.TransferClubOwnership;

internal sealed class TransferClubOwnershipCommandHandler(ClubChangeRunner runner) : ICommandHandler<TransferClubOwnershipCommand>
{
    public Task<Result> Handle(TransferClubOwnershipCommand command, CancellationToken cancellationToken) =>
        runner.RunAsync(command.ClubId, command.ActorId, club => club.TransferOwnership(command.ActorId, command.UserId), cancellationToken);
}
