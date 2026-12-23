using Common.Application.Messaging;

namespace SocialService.Application.Clubs.UpdateClub;

public sealed record UpdateClubCommand(Guid ClubId, Guid EditorId, ClubInput Input) : ICommand;
