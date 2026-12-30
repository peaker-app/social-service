using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Common;
using SocialService.Domain.PushDevices;

namespace SocialService.Application.PushDevices.RegisterPushDevice;

internal sealed class RegisterPushDeviceCommandHandler(IPushDeviceRepository deviceRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<RegisterPushDeviceCommand>
{
    public async Task<Result> Handle(RegisterPushDeviceCommand command, CancellationToken cancellationToken)
    {
        PushDeviceRegistration registration = new(
            command.InstallationId,
            command.UserId,
            command.Token!,
            EnumCatalog.Parse<PushPlatform>(command.Platform),
            command.Locale!);

        await ReleaseTokenAsync(registration, cancellationToken);
        await MakeRoomAsync(registration, cancellationToken);
        await UpsertAsync(registration, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private async Task ReleaseTokenAsync(PushDeviceRegistration registration, CancellationToken cancellationToken)
    {
        PushDevice? holder = await deviceRepository.GetByTokenAsync(registration.Token, cancellationToken);

        if (holder is not null && holder.InstallationId != registration.InstallationId)
        {
            deviceRepository.Remove(holder);
        }
    }

    private async Task MakeRoomAsync(PushDeviceRegistration registration, CancellationToken cancellationToken)
    {
        IReadOnlyList<PushDevice> others = [.. (await deviceRepository.ListForUserAsync(registration.UserId, cancellationToken))
            .Where(device => device.InstallationId != registration.InstallationId && device.Token != registration.Token)
            .OrderBy(device => device.UpdatedAtUtc)];

        foreach (PushDevice stale in others.Take(Math.Max(0, others.Count - (PushDevice.MaxPerUser - 1))))
        {
            deviceRepository.Remove(stale);
        }
    }

    private async Task UpsertAsync(PushDeviceRegistration registration, CancellationToken cancellationToken)
    {
        PushDevice? existing = await deviceRepository.GetByInstallationAsync(registration.InstallationId, cancellationToken);

        if (existing is null)
        {
            deviceRepository.Add(PushDevice.Register(registration));
        }
        else
        {
            existing.Refresh(registration);
        }
    }
}
