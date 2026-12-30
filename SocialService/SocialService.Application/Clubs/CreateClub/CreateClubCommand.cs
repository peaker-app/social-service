using Common.Application.Messaging;

namespace SocialService.Application.Clubs.CreateClub;

public sealed record CreateClubCommand(Guid CreatorId, ClubInput Input) : ICommand<ClubDetailResponse>;
