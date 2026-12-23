using CloudinaryDotNet;
using Microsoft.Extensions.Options;

namespace SocialService.Infrastructure.ExternalServices.ClubAvatars;

internal sealed class CloudinaryFactory
{
    public CloudinaryFactory(IOptions<CloudinaryOptions> options)
    {
        Options = options.Value;
        Client = new Cloudinary(new Account(Options.CloudName, Options.ApiKey, Options.ApiSecret));
        Client.Api.Secure = true;
    }

    public CloudinaryOptions Options { get; }

    public Cloudinary Client { get; }
}
