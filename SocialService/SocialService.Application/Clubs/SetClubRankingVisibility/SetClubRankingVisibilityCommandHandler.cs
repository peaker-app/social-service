using Common.Application.Messaging;
using Common.Domain.Results;

namespace SocialService.Application.Clubs.SetClubRankingVisibility;

internal sealed class SetClubRankingVisibilityCommandHandler(ClubChangeRunner runner) : ICommandHandler<SetClubRankingVisibilityCommand>
{
    public Task<Result> Handle(SetClubRankingVisibilityCommand command, CancellationToken cancellationToken) =>
        runner.RunAsync(command.ClubId, command.ActorId, club => club.SetRankingVisibility(command.ActorId, command.Visible!.Value), cancellationToken);
}
