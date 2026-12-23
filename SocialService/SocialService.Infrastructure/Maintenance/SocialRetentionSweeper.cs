using Common.Application.Abstractions;
using Common.Domain.Results;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SocialService.Application.Moderation.AnonymizeExpiredNotifiers;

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
        DateTime cutoff = dateTimeProvider.UtcNow - options.Value.NotifierData;

        Result<int> result = await sender.Send(new AnonymizeExpiredNotifiersCommand(cutoff), cancellationToken);

        if (result.IsFailure)
        {
            logger.LogWarning("Social retention sweep reported {ErrorCode}", result.Error.Code);
            return;
        }

        logger.LogInformation("Social retention sweep anonymized {Notifiers} notifiers", result.Value);
    }
}
