using Common.Domain.Results;
using SocialService.Domain.Blocks;
using SocialService.Domain.Common;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;

namespace SocialService.Application.Kudos.Access;

internal sealed class FeedAscentAccess(
    IFeedAscentRepository feedAscentRepository,
    ISocialProfileRepository profileRepository,
    IFollowRepository followRepository,
    IBlockRepository blockRepository)
{
    public async Task<Result<FeedAscent>> EnsureVisibleAsync(
        Guid ascentId,
        Guid? viewerId,
        CancellationToken cancellationToken)
    {
        FeedAscent? ascent = await feedAscentRepository.GetAsync(ascentId, cancellationToken);

        if (ascent is null || !ascent.IsListable)
        {
            return Result.Failure<FeedAscent>(SocialErrors.AscentNotFound);
        }

        FeedAudience audience = ascent.WithCompanionAccess(
            await AudienceAsync(ascent.UserId, viewerId, cancellationToken),
            viewerId);
        SocialProfile? owner = audience is FeedAudience.Owner
            ? null
            : await profileRepository.GetByUserIdAsync(ascent.UserId, cancellationToken);

        return audience is FeedAudience.Owner || IsVisibleThroughOwner(ascent, audience, owner)
            ? ascent
            : Result.Failure<FeedAscent>(SocialErrors.AscentNotFound);
    }

    private static bool IsVisibleThroughOwner(FeedAscent ascent, FeedAudience audience, SocialProfile? owner) =>
        owner is { IsHidden: false } && ascent.IsVisibleTo(audience, owner.IsPublic);

    private async Task<FeedAudience> AudienceAsync(Guid ownerId, Guid? viewerId, CancellationToken cancellationToken)
    {
        if (viewerId is not Guid viewer)
        {
            return FeedAudience.Stranger;
        }

        if (viewer == ownerId)
        {
            return FeedAudience.Owner;
        }

        if (await blockRepository.ExistsBetweenAsync(viewer, ownerId, cancellationToken))
        {
            return FeedAudience.Blocked;
        }

        Follow? follow = await followRepository.GetAsync(viewer, ownerId, cancellationToken);

        return follow is { IsAccepted: true } ? FeedAudience.Follower : FeedAudience.Stranger;
    }
}
