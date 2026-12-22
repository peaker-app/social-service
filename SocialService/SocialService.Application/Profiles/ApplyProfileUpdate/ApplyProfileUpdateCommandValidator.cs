using FluentValidation;

namespace SocialService.Application.Profiles.ApplyProfileUpdate;

internal sealed class ApplyProfileUpdateCommandValidator : AbstractValidator<ApplyProfileUpdateCommand>
{
    public ApplyProfileUpdateCommandValidator()
    {
        RuleFor(command => command.UserId).NotEmpty();
        RuleFor(command => command.Visibility).IsInEnum();
    }
}
