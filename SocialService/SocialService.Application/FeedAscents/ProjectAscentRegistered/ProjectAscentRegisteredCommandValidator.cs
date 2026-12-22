using FluentValidation;

namespace SocialService.Application.FeedAscents.ProjectAscentRegistered;

internal sealed class ProjectAscentRegisteredCommandValidator : AbstractValidator<ProjectAscentRegisteredCommand>
{
    public ProjectAscentRegisteredCommandValidator()
    {
        RuleFor(command => command.Registration.Change.AscentId).NotEmpty();
        RuleFor(command => command.Registration.Change.UserId).NotEmpty();
        RuleFor(command => command.Registration.Change.Visibility).IsInEnum();
        RuleFor(command => command.Registration.Peak.Name).NotEmpty();
    }
}
