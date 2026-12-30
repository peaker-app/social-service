using Common.Application.Messaging;

namespace SocialService.Application.Clubs.ChangeClubMemberRole;

public sealed record ChangeClubMemberRoleCommand(Guid ClubId, Guid ActorId, Guid UserId, string? Role) : ICommand;
