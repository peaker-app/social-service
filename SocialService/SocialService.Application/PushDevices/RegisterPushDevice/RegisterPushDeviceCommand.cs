using Common.Application.Messaging;

namespace SocialService.Application.PushDevices.RegisterPushDevice;

public sealed record RegisterPushDeviceCommand(Guid InstallationId, Guid UserId, string? Token, string? Platform, string? Locale) : ICommand;
