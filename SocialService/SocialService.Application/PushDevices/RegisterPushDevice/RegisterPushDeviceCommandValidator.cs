using FluentValidation;
using SocialService.Domain.Common;
using SocialService.Domain.PushDevices;

namespace SocialService.Application.PushDevices.RegisterPushDevice;

internal sealed class RegisterPushDeviceCommandValidator : AbstractValidator<RegisterPushDeviceCommand>
{
    public RegisterPushDeviceCommandValidator()
    {
        RuleFor(command => command.InstallationId).NotEmpty();
        RuleFor(command => command.UserId).NotEmpty();
        RuleFor(command => command.Token)
            .NotEmpty()
            .MaximumLength(PushDevice.MaxTokenLength)
            .OverridePropertyName("token")
            .WithMessage($"El token es obligatorio y no puede pasar de {PushDevice.MaxTokenLength} caracteres.");
        RuleFor(command => command.Platform)
            .Must(EnumCatalog.IsDefined<PushPlatform>)
            .OverridePropertyName("platform")
            .WithMessage("La plataforma debe ser Android o Ios.");
        RuleFor(command => command.Locale)
            .NotEmpty()
            .MaximumLength(PushDevice.MaxLocaleLength)
            .OverridePropertyName("locale")
            .WithMessage($"El idioma es obligatorio y no puede pasar de {PushDevice.MaxLocaleLength} caracteres.");
    }
}
