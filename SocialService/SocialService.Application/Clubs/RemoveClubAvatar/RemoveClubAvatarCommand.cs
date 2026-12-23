using Common.Application.Messaging;

namespace SocialService.Application.Clubs.RemoveClubAvatar;

public sealed record RemoveClubAvatarCommand(Guid ClubId, Guid ActorId) : ICommand;
