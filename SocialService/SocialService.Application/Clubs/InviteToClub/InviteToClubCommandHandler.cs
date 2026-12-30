using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Notifications;
using SocialService.Domain.Blocks;
using SocialService.Domain.Clubs;
using SocialService.Domain.Common;
using SocialService.Domain.Profiles;

namespace SocialService.Application.Clubs.InviteToClub;

internal sealed class InviteToClubCommandHandler(
    ClubChangeRunner runner,
    ClubBlockGuard clubBlockGuard,
    ISocialProfileRepository profileRepository,
    IBlockRepository blockRepository,
    Notifier notifier) : ICommandHandler<InviteToClubCommand>
{
    public async Task<Result> Handle(InviteToClubCommand command, CancellationToken cancellationToken)
    {
        Result<Club> club = await runner.FindVisibleAsync(command.ClubId, command.ActorId, cancellationToken);
        Result invited = club.IsSuccess ? await InviteAsync(club.Value, command, cancellationToken) : club;

        if (invited.IsSuccess)
        {
            await notifier.InvitedAsync(club.Value, command.ActorId, command.UserId, cancellationToken);
            await runner.SaveAsync(cancellationToken);
        }

        return invited;
    }

    private async Task<Result> InviteAsync(Club club, InviteToClubCommand command, CancellationToken cancellationToken)
    {
        if (!club.CanManage(command.ActorId))
        {
            return Result.Failure(ClubErrors.NotFound);
        }

        SocialProfile? invitee = await profileRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        bool reachable = invitee is { IsHidden: false }
            && !await blockRepository.ExistsBetweenAsync(command.ActorId, command.UserId, cancellationToken)
            && !await clubBlockGuard.IsShutOutAsync(club, command.UserId, cancellationToken);

        return reachable ? club.Invite(command.ActorId, command.UserId) : Result.Failure(SocialErrors.UserNotFound);
    }
}
