namespace SocialService.Domain.FeedAscents;

public sealed class FeedAscentCompanion
{
    private FeedAscentCompanion()
    {
    }

    private FeedAscentCompanion(Guid ascentId, Guid userId)
    {
        AscentId = ascentId;
        UserId = userId;
    }

    public Guid AscentId { get; private set; }

    public Guid UserId { get; private set; }

    internal static FeedAscentCompanion Of(Guid ascentId, Guid userId) => new(ascentId, userId);
}
