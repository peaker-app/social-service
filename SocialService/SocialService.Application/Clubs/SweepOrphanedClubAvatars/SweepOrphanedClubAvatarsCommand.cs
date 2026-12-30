using Common.Application.Messaging;

namespace SocialService.Application.Clubs.SweepOrphanedClubAvatars;

public sealed record SweepOrphanedClubAvatarsCommand(DateTime UploadedBeforeUtc) : ICommand<ClubAvatarSweepResponse>;
