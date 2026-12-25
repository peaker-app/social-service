using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.PushDevices;

namespace SocialService.Application.PushDevices.UnregisterPushDevice;

internal sealed class UnregisterPushDeviceCommandHandler(IPushDeviceRepository deviceRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<UnregisterPushDeviceCommand>
{
    public async Task<Result> Handle(UnregisterPushDeviceCommand command, CancellationToken cancellationToken)
    {
        PushDevice? device = await deviceRepository.GetByInstallationAsync(command.InstallationId, cancellationToken);

        if (device is not null && device.BelongsTo(command.UserId))
        {
            deviceRepository.Remove(device);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
