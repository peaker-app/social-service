using FluentValidation;

namespace SocialService.Application.Users.DeleteUserSocialData;

internal sealed class DeleteUserSocialDataCommandValidator : AbstractValidator<DeleteUserSocialDataCommand>
{
    public DeleteUserSocialDataCommandValidator() => RuleFor(command => command.UserId).NotEmpty();
}
