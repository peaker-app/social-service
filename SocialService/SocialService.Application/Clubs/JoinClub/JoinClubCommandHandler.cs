using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Notifications;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs.JoinClub;

internal sealed class JoinClubCommandHandler(ClubChangeRunner runner, ClubBlockGuard blockGuard, Notifier notifier)
    : ICommandHandler<JoinClubCommand, JoinClubResponse>
{
    public async Task<Result<JoinClubResponse>> Handle(JoinClubCommand command, CancellationToken cancellationToken)
    {
        Result<Club> club = await runner.FindVisibleAsync(command.ClubId, command.ActorId, cancellationToken);

        if (club.IsFailure)
        {
            return Result.Failure<JoinClubResponse>(club.Error);
        }

        if (await blockGuard.IsShutOutAsync(club.Value, command.ActorId, cancellationToken))
        {
            return Result.Failure<JoinClubResponse>(ClubErrors.JoinNotAllowed);
        }

        Result<ClubMembershipStatus> joined = club.Value.Join(command.ActorId, runner.Now);

        if (joined.IsFailure)
        {
            return Result.Failure<JoinClubResponse>(joined.Error);
        }

        if (joined.Value == ClubMembershipStatus.Requested)
        {
            await notifier.JoinRequestedAsync(club.Value, command.ActorId, cancellationToken);
        }

        await runner.SaveAsync(cancellationToken);

        return new JoinClubResponse(command.ClubId, joined.Value.ToString());
    }
}
