using Common.Application.Abstractions;
using Common.Domain.Results;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SocialService.Application.Moderation.AnonymizeExpiredNotifiers;
using SocialService.Application.Notifications.PurgeExpiredNotifications;
using SocialService.Domain.Notifications;

namespace SocialService.Infrastructure.Maintenance;

public sealed class SocialRetentionSweeper(
    IServiceScopeFactory scopeFactory,
    IDateTimeProvider dateTimeProvider,
    IOptions<DataRetentionOptions> options,
    ILogger<SocialRetentionSweeper> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            return;
        }

        using PeriodicTimer timer = new(options.Value.Interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
#pragma warning disable CA1031
            try
            {
                await SweepAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Social retention sweep failed");
            }
#pragma warning restore CA1031
        }
    }

    private async Task SweepAsync(CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        ISender sender = scope.ServiceProvider.GetRequiredService<ISender>();
        DateTime now = dateTimeProvider.UtcNow;

        Report("anonymized notifiers", await sender.Send(new AnonymizeExpiredNotifiersCommand(now - options.Value.NotifierData), cancellationToken));
        Report("purged notifications", await sender.Send(new PurgeExpiredNotificationsCommand(PurgeAt(now)), cancellationToken));
    }

    private NotificationPurge PurgeAt(DateTime now) =>
        new(now - options.Value.ReadNotifications, now - options.Value.UnreadNotifications, now - options.Value.ModerationNotifications);

    private void Report(string step, Result<int> result)
    {
        if (result.IsFailure)
        {
            logger.LogWarning("Social retention sweep step {Step} reported {ErrorCode}", step, result.Error.Code);
            return;
        }

        logger.LogInformation("Social retention sweep {Step}: {Count}", step, result.Value);
    }
}
