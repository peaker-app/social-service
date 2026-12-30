namespace SocialService.Domain.Kudos;

public sealed record KudoDraft(Guid AscentId, Guid AscentOwnerId, Guid GiverId, DateTime GivenAtUtc);
