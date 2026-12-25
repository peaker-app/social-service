namespace SocialService.Domain.Rankings;

public sealed record RankingEntry(int Position, Guid UserId, long Value);
