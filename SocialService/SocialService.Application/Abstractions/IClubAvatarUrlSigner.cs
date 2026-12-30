namespace SocialService.Application.Abstractions;

public interface IClubAvatarUrlSigner
{
    string Sign(string publicId, TimeSpan lifetime);
}
