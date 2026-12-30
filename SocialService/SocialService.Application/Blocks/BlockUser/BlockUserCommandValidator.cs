using FluentValidation;

namespace SocialService.Application.Blocks.BlockUser;

internal sealed class BlockUserCommandValidator : AbstractValidator<BlockUserCommand>
{
    public BlockUserCommandValidator()
    {
        RuleFor(command => command.BlockerId).NotEmpty();
        RuleFor(command => command.BlockedId).NotEmpty();
    }
}
