using Common.Domain.Results;
using SocialService.Domain.Clubs;
using SocialService.Domain.Comments;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Moderation;
using SocialService.Domain.Profiles;

namespace SocialService.Application.Moderation.ModerateContent;

internal sealed class ModerationTargetResolver(
    IFeedAscentRepository feedAscentRepository,
    ISocialProfileRepository profileRepository,
    ICommentRepository commentRepository,
    IClubRepository clubRepository)
{
    public Task<Result<ModeratedContent>> ResolveAsync(ModerationTarget target, CancellationToken cancellationToken) =>
        target.Type switch
        {
            ModerationTargetType.Ascent => AscentAsync(target, cancellationToken),
            ModerationTargetType.Photo => PhotoAsync(target, cancellationToken),
            ModerationTargetType.Comment => CommentAsync(target, cancellationToken),
            ModerationTargetType.Club => ClubAsync(target, cancellationToken),
            _ => ProfileAsync(target, cancellationToken)
        };

    private async Task<Result<ModeratedContent>> AscentAsync(ModerationTarget target, CancellationToken cancellationToken)
    {
        FeedAscent? ascent = await ExistingAscentAsync(target.Id, cancellationToken);

        return ascent is null
            ? Result.Failure<ModeratedContent>(ModerationErrors.TargetNotFound)
            : new ModeratedContent(target, ascent.UserId, ascent);
    }

    private async Task<Result<ModeratedContent>> PhotoAsync(ModerationTarget target, CancellationToken cancellationToken)
    {
        FeedAscent? ascent = target.AscentId is { } ascentId
            ? await ExistingAscentAsync(ascentId, cancellationToken)
            : null;

        return ascent is null
            ? Result.Failure<ModeratedContent>(ModerationErrors.TargetNotFound)
            : new ModeratedContent(target, ascent.UserId, null);
    }

    private async Task<Result<ModeratedContent>> ProfileAsync(ModerationTarget target, CancellationToken cancellationToken)
    {
        SocialProfile? profile = await profileRepository.GetByUserIdAsync(target.Id, cancellationToken);

        return profile is null
            ? Result.Failure<ModeratedContent>(ModerationErrors.TargetNotFound)
            : new ModeratedContent(target, profile.Id, profile);
    }

    private async Task<Result<ModeratedContent>> CommentAsync(ModerationTarget target, CancellationToken cancellationToken)
    {
        Comment? comment = await commentRepository.GetAsync(target.Id, cancellationToken);

        return comment is null
            ? Result.Failure<ModeratedContent>(ModerationErrors.TargetNotFound)
            : new ModeratedContent(target with { AscentId = comment.AscentId }, comment.AuthorId, comment);
    }

    private async Task<Result<ModeratedContent>> ClubAsync(ModerationTarget target, CancellationToken cancellationToken)
    {
        Club? club = await clubRepository.GetAsync(target.Id, cancellationToken);

        return club?.OwnerId is { } ownerId
            ? new ModeratedContent(target, ownerId, club)
            : Result.Failure<ModeratedContent>(ModerationErrors.TargetNotFound);
    }

    private async Task<FeedAscent?> ExistingAscentAsync(Guid ascentId, CancellationToken cancellationToken)
    {
        FeedAscent? ascent = await feedAscentRepository.GetAsync(ascentId, cancellationToken);

        return ascent is { IsDeleted: false } ? ascent : null;
    }
}
