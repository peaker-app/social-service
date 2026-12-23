using FluentValidation;

namespace SocialService.Application.Clubs.UploadClubAvatar;

internal sealed class UploadClubAvatarCommandValidator : AbstractValidator<UploadClubAvatarCommand>
{
    public UploadClubAvatarCommandValidator()
    {
        RuleFor(command => command.ClubId).NotEmpty();
        RuleFor(command => command.ActorId).NotEmpty();
        RuleFor(command => command.Upload.Content.Length).GreaterThan(0).OverridePropertyName("file");
        RuleFor(command => command.Upload.FileName).NotEmpty().OverridePropertyName("file");
    }
}
