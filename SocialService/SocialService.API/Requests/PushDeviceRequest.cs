using SocialService.Application.PushDevices.RegisterPushDevice;

namespace SocialService.API.Requests;

public sealed record PushDeviceRequest(string? Token, string? Platform, string? Locale)
{
    public RegisterPushDeviceCommand ToCommand(Guid installationId, Guid userId) => new(installationId, userId, Token, Platform, Locale);
}
