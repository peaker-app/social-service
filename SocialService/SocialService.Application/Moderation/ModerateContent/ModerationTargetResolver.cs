using Common.Domain.Results;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Moderation;
using SocialService.Domain.Profiles;

namespace SocialService.Application.Moderation.ModerateContent;

internal sealed class ModerationTargetResolver(
    IFeedAscentRepository feedAscentRepository,
    ISocialProfileRepository profileRepository)
{
    public Task<Result<ModeratedContent>> ResolveAsync(ModerationTarget target, CancellationToken cancellationToken) =>
        target.Type switch
        {
            ModerationTargetType.Ascent => AscentAsync(target, cancellationToken),
            ModerationTargetType.Photo => PhotoAsync(target, cancellationToken),
            _ => ProfileAsync(target, cancellationToken)
        };

    private async Task<Result<ModeratedContent>> AscentAsync(ModerationTarget target, CancellationToken cancellationToken)
    {
        FeedAscent? ascent = await ExistingAscentAsync(target.Id, cancellationToken);

        return ascent is null
            ? Result.Failure<ModeratedContent>(ModerationErrors.TargetNotFound)
            : new ModeratedContent(target, ascent.UserId, ascent, null);
    }

    private async Task<Result<ModeratedContent>> PhotoAsync(ModerationTarget target, CancellationToken cancellationToken)
    {
        FeedAscent? ascent = target.AscentId is { } ascentId
            ? await ExistingAscentAsync(ascentId, cancellationToken)
            : null;

        return ascent is null
            ? Result.Failure<ModeratedContent>(ModerationErrors.TargetNotFound)
            : new ModeratedContent(target, ascent.UserId, null, null);
    }

    private async Task<Result<ModeratedContent>> ProfileAsync(ModerationTarget target, CancellationToken cancellationToken)
    {
        SocialProfile? profile = await profileRepository.GetByUserIdAsync(target.Id, cancellationToken);

        return profile is null
            ? Result.Failure<ModeratedContent>(ModerationErrors.TargetNotFound)
            : new ModeratedContent(target, profile.Id, null, profile);
    }

    private async Task<FeedAscent?> ExistingAscentAsync(Guid ascentId, CancellationToken cancellationToken)
    {
        FeedAscent? ascent = await feedAscentRepository.GetAsync(ascentId, cancellationToken);

        return ascent is { IsDeleted: false } ? ascent : null;
    }
}
