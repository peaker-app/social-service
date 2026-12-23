using Common.Domain.Results;
using SocialService.Application.Blocks;
using SocialService.Application.Kudos.Access;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Moderation;
using SocialService.Domain.Profiles;

namespace SocialService.Application.Moderation.Access;

internal sealed class ReportTargetAccess(
    FeedAscentAccess ascentAccess,
    ISocialProfileRepository profileRepository,
    BlockGuard blockGuard)
{
    public Task<Result<Guid>> ResolveOwnerAsync(ModerationTarget target, Guid reporterId, CancellationToken cancellationToken) =>
        target.Type switch
        {
            ModerationTargetType.Ascent => OwnerOfAscentAsync(target.Id, reporterId, cancellationToken),
            ModerationTargetType.Photo when target.AscentId is { } ascentId =>
                OwnerOfAscentAsync(ascentId, reporterId, cancellationToken),
            ModerationTargetType.Profile => OwnerOfProfileAsync(target.Id, reporterId, cancellationToken),
            _ => Task.FromResult(Result.Failure<Guid>(ReportErrors.TargetNotFound))
        };

    private async Task<Result<Guid>> OwnerOfAscentAsync(Guid ascentId, Guid reporterId, CancellationToken cancellationToken)
    {
        Result<FeedAscent> ascent = await ascentAccess.EnsureVisibleAsync(ascentId, reporterId, cancellationToken);

        return ascent.IsSuccess ? ascent.Value.UserId : Result.Failure<Guid>(ReportErrors.TargetNotFound);
    }

    private async Task<Result<Guid>> OwnerOfProfileAsync(Guid userId, Guid reporterId, CancellationToken cancellationToken)
    {
        SocialProfile? profile = await profileRepository.GetByUserIdAsync(userId, cancellationToken);

        return profile is null || !profile.IsVisibleTo(reporterId)
            || await blockGuard.IsBlockedAsync(userId, reporterId, cancellationToken)
            ? Result.Failure<Guid>(ReportErrors.TargetNotFound)
            : userId;
    }
}
