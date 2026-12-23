using Common.Application.Messaging;

namespace SocialService.Application.Clubs.LeaveClub;

public sealed record LeaveClubCommand(Guid ClubId, Guid ActorId) : ICommand;
