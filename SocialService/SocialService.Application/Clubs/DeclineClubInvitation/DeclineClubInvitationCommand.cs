using Common.Application.Messaging;

namespace SocialService.Application.Clubs.DeclineClubInvitation;

public sealed record DeclineClubInvitationCommand(Guid ClubId, Guid ActorId) : ICommand;
