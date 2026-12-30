using SocialService.Application.Abstractions;

namespace SocialService.Infrastructure.Push;

internal sealed class DisabledPushSender : IPushSender
{
    public Task<PushOutcome> SendAsync(PushMessage message, CancellationToken cancellationToken) =>
        Task.FromResult(PushOutcome.Delivered);
}
