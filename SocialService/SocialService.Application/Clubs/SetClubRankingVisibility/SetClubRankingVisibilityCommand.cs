using Common.Application.Messaging;

namespace SocialService.Application.Clubs.SetClubRankingVisibility;

public sealed record SetClubRankingVisibilityCommand(Guid ClubId, Guid ActorId, bool? Visible) : ICommand;
