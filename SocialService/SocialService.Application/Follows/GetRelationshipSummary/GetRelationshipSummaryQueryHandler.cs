using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Application.Blocks;
using SocialService.Domain.Common;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;

namespace SocialService.Application.Follows.GetRelationshipSummary;

internal sealed class GetRelationshipSummaryQueryHandler(
    ISocialProfileRepository profileRepository,
    IFollowRepository followRepository,
    IFollowReader reader,
    BlockGuard blockGuard) : IQueryHandler<GetRelationshipSummaryQuery, RelationshipSummaryResponse>
{
    public async Task<Result<RelationshipSummaryResponse>> Handle(
        GetRelationshipSummaryQuery query,
        CancellationToken cancellationToken)
    {
        SocialProfile? owner = await profileRepository.GetByUserIdAsync(query.OwnerId, cancellationToken);

        if (owner is null || !owner.IsVisibleTo(query.RequesterId)
            || await blockGuard.IsBlockedAsync(query.OwnerId, query.RequesterId, cancellationToken))
        {
            return Result.Failure<RelationshipSummaryResponse>(SocialErrors.UserNotFound);
        }

        FollowCounts counts = await reader.CountAsync(query.OwnerId, cancellationToken);
        Relationship? relationship = await ResolveRelationshipAsync(query, cancellationToken);

        return new RelationshipSummaryResponse(
            query.OwnerId, counts.Followers, counts.Following, relationship?.ToString());
    }

    private async Task<Relationship?> ResolveRelationshipAsync(
        GetRelationshipSummaryQuery query,
        CancellationToken cancellationToken)
    {
        if (query.RequesterId is not { } requesterId || requesterId == query.OwnerId)
        {
            return null;
        }

        Follow? outgoing = await followRepository.GetAsync(requesterId, query.OwnerId, cancellationToken);

        if (outgoing is not null)
        {
            return outgoing.IsAccepted ? Relationship.Following : Relationship.Requested;
        }

        Follow? incoming = await followRepository.GetAsync(query.OwnerId, requesterId, cancellationToken);

        return incoming is { IsAccepted: true } ? Relationship.FollowsYou : Relationship.None;
    }
}
