using FluentValidation;

namespace SocialService.Application.PushDevices.UnregisterPushDevice;

internal sealed class UnregisterPushDeviceCommandValidator : AbstractValidator<UnregisterPushDeviceCommand>
{
    public UnregisterPushDeviceCommandValidator()
    {
        RuleFor(command => command.InstallationId).NotEmpty();
        RuleFor(command => command.UserId).NotEmpty();
    }
}
