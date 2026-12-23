using CloudinaryDotNet;
using Common.Application.Abstractions;
using SocialService.Application.Abstractions;

namespace SocialService.Infrastructure.ExternalServices.ClubAvatars;

internal sealed class CloudinaryClubAvatarUrlSigner(CloudinaryFactory cloudinaryFactory, IDateTimeProvider dateTimeProvider)
    : IClubAvatarUrlSigner
{
    public string Sign(string publicId, TimeSpan lifetime)
    {
        Url url = cloudinaryFactory.Client.Api.UrlImgUp
            .Secure(true)
            .Type(ClubAvatarDelivery.AuthenticatedType)
            .Signed(true);

        return string.IsNullOrWhiteSpace(cloudinaryFactory.Options.AuthTokenKey)
            ? url.BuildUrl(publicId)
            : url.AuthToken(ExpiringToken(lifetime)).BuildUrl(publicId);
    }

    private AuthToken ExpiringToken(TimeSpan lifetime) =>
        new AuthToken(cloudinaryFactory.Options.AuthTokenKey)
            .StartTime(new DateTimeOffset(dateTimeProvider.UtcNow, TimeSpan.Zero).ToUnixTimeSeconds())
            .Duration((long)lifetime.TotalSeconds);
}
