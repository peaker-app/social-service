using FluentValidation;

namespace SocialService.Application.Blocks.UnblockUser;

internal sealed class UnblockUserCommandValidator : AbstractValidator<UnblockUserCommand>
{
    public UnblockUserCommandValidator()
    {
        RuleFor(command => command.BlockerId).NotEmpty();
        RuleFor(command => command.BlockedId).NotEmpty();
    }
}
