namespace SocialService.Domain.Clubs;

public static class ClubAvatarConstraints
{
    public const long MaxSizeBytes = 5L * 1024 * 1024;

    public const int MaxRequestSizeBytes = (int)MaxSizeBytes + (64 * 1024);

    public const int MaxPublicIdLength = 255;
}
