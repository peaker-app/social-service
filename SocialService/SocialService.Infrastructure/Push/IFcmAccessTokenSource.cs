namespace SocialService.Infrastructure.Push;

internal interface IFcmAccessTokenSource
{
    Task<string> GetAsync(CancellationToken cancellationToken);
}
