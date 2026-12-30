using FluentValidation;

namespace SocialService.Application.Clubs.SweepOrphanedClubAvatars;

internal sealed class SweepOrphanedClubAvatarsCommandValidator : AbstractValidator<SweepOrphanedClubAvatarsCommand>
{
    public SweepOrphanedClubAvatarsCommandValidator() => RuleFor(command => command.UploadedBeforeUtc).NotEmpty();
}
