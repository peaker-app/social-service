using FluentValidation;

namespace SocialService.Application.FeedAscents.ProjectAscentUpdated;

internal sealed class ProjectAscentUpdatedCommandValidator : AbstractValidator<ProjectAscentUpdatedCommand>
{
    public ProjectAscentUpdatedCommandValidator()
    {
        RuleFor(command => command.Change.AscentId).NotEmpty();
        RuleFor(command => command.Change.UserId).NotEmpty();
        RuleFor(command => command.Change.Visibility).IsInEnum();
    }
}
