using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Clubs;
using SocialService.Domain.Common;

namespace SocialService.Application.Clubs.ChangeClubMemberRole;

internal sealed class ChangeClubMemberRoleCommandHandler(ClubChangeRunner runner) : ICommandHandler<ChangeClubMemberRoleCommand>
{
    public Task<Result> Handle(ChangeClubMemberRoleCommand command, CancellationToken cancellationToken) =>
        runner.RunAsync(command.ClubId, command.ActorId, club => club.ChangeRole(command.ActorId, command.UserId, EnumCatalog.Parse<ClubRole>(command.Role)), cancellationToken);
}
