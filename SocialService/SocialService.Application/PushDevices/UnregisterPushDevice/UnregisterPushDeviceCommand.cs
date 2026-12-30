using Common.Application.Messaging;

namespace SocialService.Application.PushDevices.UnregisterPushDevice;

public sealed record UnregisterPushDeviceCommand(Guid InstallationId, Guid UserId) : ICommand;
