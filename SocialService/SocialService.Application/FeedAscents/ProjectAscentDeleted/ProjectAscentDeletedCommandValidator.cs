using FluentValidation;

namespace SocialService.Application.FeedAscents.ProjectAscentDeleted;

internal sealed class ProjectAscentDeletedCommandValidator : AbstractValidator<ProjectAscentDeletedCommand>
{
    public ProjectAscentDeletedCommandValidator()
    {
        RuleFor(command => command.AscentId).NotEmpty();
        RuleFor(command => command.UserId).NotEmpty();
    }
}
