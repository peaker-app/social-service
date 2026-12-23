using FluentValidation;

namespace SocialService.Application.Clubs.RemoveClubAvatar;

internal sealed class RemoveClubAvatarCommandValidator : AbstractValidator<RemoveClubAvatarCommand>
{
    public RemoveClubAvatarCommandValidator()
    {
        RuleFor(command => command.ClubId).NotEmpty();
        RuleFor(command => command.ActorId).NotEmpty();
    }
}
