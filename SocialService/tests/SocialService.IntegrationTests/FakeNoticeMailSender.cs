using System.Collections.Concurrent;
using SocialService.Infrastructure.Mail;

namespace SocialService.IntegrationTests;

public sealed class FakeNoticeMailSender : INoticeMailSender
{
    private const int PollAttempts = 20;

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);

    private readonly ConcurrentQueue<NoticeMail> _sent = new();

    public Task SendAsync(NoticeMail mail, CancellationToken cancellationToken)
    {
        _sent.Enqueue(mail);

        return Task.CompletedTask;
    }

    public IReadOnlyList<NoticeMail> SentTo(Guid reference) =>
        [.. _sent.Where(mail => mail.Reference == reference)];

    public async Task<NoticeMail?> WaitForAsync(Guid reference, NoticeMailKind kind)
    {
        for (int attempt = 0; attempt < PollAttempts; attempt++)
        {
            NoticeMail? mail = SentTo(reference).FirstOrDefault(sent => sent.Kind == kind);

            if (mail is not null)
            {
                return mail;
            }

            await Task.Delay(PollInterval);
        }

        return null;
    }
}
