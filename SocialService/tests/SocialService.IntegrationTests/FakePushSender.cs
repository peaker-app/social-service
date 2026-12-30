using System.Collections.Concurrent;
using SocialService.Application.Abstractions;

namespace SocialService.IntegrationTests;

public sealed class FakePushSender : IPushSender
{
    private const int PollAttempts = 20;

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);

    private readonly ConcurrentQueue<PushMessage> _sent = new();

    private readonly ConcurrentDictionary<string, bool> _goneTokens = new();

    public Task<PushOutcome> SendAsync(PushMessage message, CancellationToken cancellationToken)
    {
        _sent.Enqueue(message);

        return Task.FromResult(_goneTokens.ContainsKey(message.Token) ? PushOutcome.TokenGone : PushOutcome.Delivered);
    }

    public void ExpireToken(string token) => _goneTokens[token] = true;

    public IReadOnlyList<PushMessage> SentTo(string token) => [.. _sent.Where(message => message.Token == token)];

    public async Task<PushMessage?> WaitForAsync(string token)
    {
        for (int attempt = 0; attempt < PollAttempts; attempt++)
        {
            if (SentTo(token) is [var message, ..])
            {
                return message;
            }

            await Task.Delay(PollInterval);
        }

        return null;
    }
}
