using Common.Application.Messaging;
using Common.Domain.Results;

namespace SocialService.Application.Clubs.RemoveClubAvatar;

internal sealed class RemoveClubAvatarCommandHandler(ClubChangeRunner runner) : ICommandHandler<RemoveClubAvatarCommand>
{
    public Task<Result> Handle(RemoveClubAvatarCommand command, CancellationToken cancellationToken) =>
        runner.RunAsync(command.ClubId, command.ActorId, club => club.RemoveAvatar(command.ActorId), cancellationToken);
}
