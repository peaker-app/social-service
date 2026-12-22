using SocialService.Application.Follows.GetRelationship;

namespace SocialService.Application.Abstractions;

public interface IRelationshipReader
{
    Task<IReadOnlyList<RelationshipResponse>> ResolveAsync(
        Guid viewerId,
        IReadOnlyCollection<Guid> ownerIds,
        CancellationToken cancellationToken);
}
