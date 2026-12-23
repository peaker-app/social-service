using FluentValidation;

namespace SocialService.Application.Clubs.TransferClubOwnership;

internal sealed class TransferClubOwnershipCommandValidator : AbstractValidator<TransferClubOwnershipCommand>
{
    public TransferClubOwnershipCommandValidator()
    {
        RuleFor(command => command.ClubId).NotEmpty();
        RuleFor(command => command.ActorId).NotEmpty();
        RuleFor(command => command.UserId).NotEmpty();
    }
}
