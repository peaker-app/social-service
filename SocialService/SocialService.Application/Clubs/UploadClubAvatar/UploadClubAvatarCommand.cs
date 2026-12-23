using Common.Application.Messaging;
using SocialService.Application.Abstractions;

namespace SocialService.Application.Clubs.UploadClubAvatar;

public sealed record UploadClubAvatarCommand(Guid ClubId, Guid ActorId, ClubAvatarUpload Upload) : ICommand<ClubAvatarResponse>;
