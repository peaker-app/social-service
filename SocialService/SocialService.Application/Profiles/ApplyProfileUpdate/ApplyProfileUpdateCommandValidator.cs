using FluentValidation;

namespace SocialService.Application.Profiles.ApplyProfileUpdate;

internal sealed class ApplyProfileUpdateCommandValidator : AbstractValidator<ApplyProfileUpdateCommand>
{
    private const string CountryCodePattern = "^[A-Z]{2}$";

    public ApplyProfileUpdateCommandValidator()
    {
        RuleFor(command => command.UserId).NotEmpty();
        RuleFor(command => command.Profile).NotNull();
        RuleFor(command => command.Profile.Visibility).IsInEnum();
        RuleFor(command => command.Profile.CountryCode)
            .Matches(CountryCodePattern)
            .When(command => command.Profile.CountryCode is not null);
    }
}
