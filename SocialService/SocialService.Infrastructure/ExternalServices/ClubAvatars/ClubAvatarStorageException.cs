namespace SocialService.Infrastructure.ExternalServices.ClubAvatars;

public sealed class ClubAvatarStorageException : Exception
{
    public ClubAvatarStorageException()
    {
    }

    public ClubAvatarStorageException(string message) : base(message)
    {
    }

    public ClubAvatarStorageException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
