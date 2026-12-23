using FluentValidation;

namespace SocialService.Application.Clubs.RemoveClubMember;

internal sealed class RemoveClubMemberCommandValidator : AbstractValidator<RemoveClubMemberCommand>
{
    public RemoveClubMemberCommandValidator()
    {
        RuleFor(command => command.ClubId).NotEmpty();
        RuleFor(command => command.ActorId).NotEmpty();
        RuleFor(command => command.UserId).NotEmpty();
    }
}
