using Common.Application.Messaging;

namespace SocialService.Application.Clubs.RemoveClubMember;

public sealed record RemoveClubMemberCommand(Guid ClubId, Guid ActorId, Guid UserId) : ICommand;
