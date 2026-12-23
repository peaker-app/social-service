using Common.Application.Messaging;
using Common.Domain.Results;

namespace SocialService.Application.Clubs.RemoveClubMember;

internal sealed class RemoveClubMemberCommandHandler(ClubChangeRunner runner) : ICommandHandler<RemoveClubMemberCommand>
{
    public Task<Result> Handle(RemoveClubMemberCommand command, CancellationToken cancellationToken) =>
        runner.RunAsync(command.ClubId, command.ActorId, club => club.RemoveMember(command.ActorId, command.UserId), cancellationToken);
}
