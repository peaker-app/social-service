using Common.Application.Messaging;

namespace SocialService.Application.Clubs.AcceptClubInvitation;

public sealed record AcceptClubInvitationCommand(Guid ClubId, Guid ActorId) : ICommand;
