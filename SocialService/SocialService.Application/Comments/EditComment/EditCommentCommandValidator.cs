using FluentValidation;

namespace SocialService.Application.Comments.EditComment;

internal sealed class EditCommentCommandValidator : AbstractValidator<EditCommentCommand>
{
    public EditCommentCommandValidator()
    {
        RuleFor(command => command.CommentId).NotEmpty();
        RuleFor(command => command.EditorId).NotEmpty();
    }
}
