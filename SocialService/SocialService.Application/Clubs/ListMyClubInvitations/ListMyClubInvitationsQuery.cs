using Common.Application.Messaging;

namespace SocialService.Application.Clubs.ListMyClubInvitations;

public sealed record ListMyClubInvitationsQuery(Guid UserId) : IQuery<IReadOnlyList<ClubInvitationResponse>>;
