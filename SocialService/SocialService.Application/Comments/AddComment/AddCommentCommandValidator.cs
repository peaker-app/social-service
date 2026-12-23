using FluentValidation;

namespace SocialService.Application.Comments.AddComment;

internal sealed class AddCommentCommandValidator : AbstractValidator<AddCommentCommand>
{
    public AddCommentCommandValidator()
    {
        RuleFor(command => command.AscentId).NotEmpty();
        RuleFor(command => command.AuthorId).NotEmpty();
    }
}
