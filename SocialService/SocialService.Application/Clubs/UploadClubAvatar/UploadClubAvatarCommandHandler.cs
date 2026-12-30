using Common.Application.Images;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Domain.Clubs;

namespace SocialService.Application.Clubs.UploadClubAvatar;

internal sealed class UploadClubAvatarCommandHandler(
    ClubChangeRunner runner,
    IImageValidator imageValidator,
    IClubAvatarStorage avatarStorage,
    IClubAvatarUrlSigner urlSigner) : ICommandHandler<UploadClubAvatarCommand, ClubAvatarResponse>
{
    public async Task<Result<ClubAvatarResponse>> Handle(UploadClubAvatarCommand command, CancellationToken cancellationToken)
    {
        Result valid = Validate(command.Upload);
        Result<Club> club = valid.IsSuccess
            ? await runner.FindVisibleAsync(command.ClubId, command.ActorId, cancellationToken)
            : Result.Failure<Club>(valid.Error);

        if (club.IsFailure)
        {
            return Result.Failure<ClubAvatarResponse>(club.Error);
        }

        if (!club.Value.CanManage(command.ActorId))
        {
            return Result.Failure<ClubAvatarResponse>(ClubErrors.NotFound);
        }

        Result<StoredClubAvatar> stored = await avatarStorage.UploadAsync(command.Upload, cancellationToken);

        return stored.IsFailure
            ? Result.Failure<ClubAvatarResponse>(stored.Error)
            : await AttachAsync(club.Value, stored.Value, command.ActorId, cancellationToken);
    }

    private Result Validate(ClubAvatarUpload upload) =>
        imageValidator.Validate(new ImageContent(upload.Content, upload.ContentType, ClubAvatarConstraints.MaxSizeBytes)) switch
        {
            ImageRejection.None => Result.Success(),
            ImageRejection.TooLarge => Result.Failure(ClubErrors.AvatarTooLarge),
            _ => Result.Failure(ClubErrors.AvatarFormatNotSupported)
        };

    private async Task<Result<ClubAvatarResponse>> AttachAsync(
        Club club,
        StoredClubAvatar stored,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        bool persisted = false;

        try
        {
            club.SetAvatar(stored.PublicId, actorId);
            await runner.SaveAsync(cancellationToken);
            persisted = true;
        }
        finally
        {
            if (!persisted)
            {
                await avatarStorage.TryDeleteAsync(stored.PublicId, cancellationToken);
            }
        }

        return new ClubAvatarResponse(urlSigner.Sign(stored.PublicId, club.Visibility)!);
    }
}
