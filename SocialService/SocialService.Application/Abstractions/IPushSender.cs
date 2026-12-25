namespace SocialService.Application.Abstractions;

public interface IPushSender
{
    Task<PushOutcome> SendAsync(PushMessage message, CancellationToken cancellationToken);
}
