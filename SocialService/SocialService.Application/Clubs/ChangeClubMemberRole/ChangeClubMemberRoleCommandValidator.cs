using FluentValidation;
using SocialService.Domain.Clubs;
using SocialService.Domain.Common;

namespace SocialService.Application.Clubs.ChangeClubMemberRole;

internal sealed class ChangeClubMemberRoleCommandValidator : AbstractValidator<ChangeClubMemberRoleCommand>
{
    public ChangeClubMemberRoleCommandValidator()
    {
        RuleFor(command => command.ClubId).NotEmpty();
        RuleFor(command => command.ActorId).NotEmpty();
        RuleFor(command => command.UserId).NotEmpty();
        RuleFor(command => command.Role)
            .Must(EnumCatalog.IsDefined<ClubRole>)
            .OverridePropertyName("role")
            .WithMessage("El rol debe ser Admin o Member.");
    }
}
