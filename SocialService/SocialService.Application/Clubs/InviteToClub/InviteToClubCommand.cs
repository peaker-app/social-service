using Common.Application.Messaging;

namespace SocialService.Application.Clubs.InviteToClub;

public sealed record InviteToClubCommand(Guid ClubId, Guid ActorId, Guid UserId) : ICommand;
