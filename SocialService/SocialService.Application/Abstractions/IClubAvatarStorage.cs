using Common.Domain.Results;

namespace SocialService.Application.Abstractions;

public sealed record ClubAvatarUpload(ReadOnlyMemory<byte> Content, string ContentType, string FileName);

public sealed record StoredClubAvatar(string PublicId);

public interface IClubAvatarStorage
{
    Task<Result<StoredClubAvatar>> UploadAsync(ClubAvatarUpload upload, CancellationToken cancellationToken);

    Task ConfirmAsync(string publicId, CancellationToken cancellationToken);

    Task DeleteAsync(string publicId, CancellationToken cancellationToken);

    Task<bool> TryDeleteAsync(string publicId, CancellationToken cancellationToken);
}
