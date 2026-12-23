using Common.Application.Messaging;

namespace SocialService.Application.Clubs.JoinClub;

public sealed record JoinClubCommand(Guid ClubId, Guid ActorId) : ICommand<JoinClubResponse>;
