using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;

namespace SocialService.Application.Clubs.ListMyClubInvitations;

internal sealed class ListMyClubInvitationsQueryHandler(IClubReader clubReader)
    : IQueryHandler<ListMyClubInvitationsQuery, IReadOnlyList<ClubInvitationResponse>>
{
    public async Task<Result<IReadOnlyList<ClubInvitationResponse>>> Handle(
        ListMyClubInvitationsQuery query,
        CancellationToken cancellationToken) =>
        Result.Success(await clubReader.ListInvitationsAsync(query.UserId, cancellationToken));
}
