using Common.Application.Messaging;

namespace SocialService.Application.Clubs.DeleteClub;

public sealed record DeleteClubCommand(Guid ClubId, Guid RequesterId) : ICommand;
