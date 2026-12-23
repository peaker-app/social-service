using FluentValidation;

namespace SocialService.Application.Comments.DeleteComment;

internal sealed class DeleteCommentCommandValidator : AbstractValidator<DeleteCommentCommand>
{
    public DeleteCommentCommandValidator()
    {
        RuleFor(command => command.CommentId).NotEmpty();
        RuleFor(command => command.RequesterId).NotEmpty();
    }
}
