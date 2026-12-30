using SocialService.Application.Clubs.SweepOrphanedClubAvatars;
using Common.Application.Abstractions;
using Common.Domain.Results;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SocialService.Infrastructure.Maintenance;

public sealed class OrphanedClubAvatarSweeper(
    IServiceScopeFactory scopeFactory,
    IDateTimeProvider dateTimeProvider,
    IOptions<ClubAvatarSweepOptions> options,
    ILogger<OrphanedClubAvatarSweeper> logger) : BackgroundService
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
                logger.LogError(exception, "Orphaned club avatar sweep failed");
            }
#pragma warning restore CA1031
        }
    }

    private async Task SweepAsync(CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        ISender sender = scope.ServiceProvider.GetRequiredService<ISender>();

        SweepOrphanedClubAvatarsCommand command = new(dateTimeProvider.UtcNow - options.Value.Retention);
        Result<ClubAvatarSweepResponse> result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            logger.LogWarning("Orphaned club avatar sweep reported {ErrorCode}", result.Error.Code);
            return;
        }

        logger.LogInformation(
            "Orphaned club avatar sweep removed {QuarantinedRemoved} quarantined and {UnreferencedRemoved} unreferenced assets",
            result.Value.QuarantinedRemoved,
            result.Value.UnreferencedRemoved);
    }
}
