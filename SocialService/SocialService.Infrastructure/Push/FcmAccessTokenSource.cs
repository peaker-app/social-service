using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Options;

namespace SocialService.Infrastructure.Push;

internal sealed class FcmAccessTokenSource(IOptions<PushOptions> options) : IFcmAccessTokenSource
{
    private const string MessagingScope = "https://www.googleapis.com/auth/firebase.messaging";

    private readonly Lazy<ITokenAccess> credential = new(() =>
        CredentialFactory.FromJson<ServiceAccountCredential>(options.Value.ServiceAccountJson!)
            .ToGoogleCredential()
            .CreateScoped(MessagingScope));

    public Task<string> GetAsync(CancellationToken cancellationToken) =>
        credential.Value.GetAccessTokenForRequestAsync(cancellationToken: cancellationToken);
}
