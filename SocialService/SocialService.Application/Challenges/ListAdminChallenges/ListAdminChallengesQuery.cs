using Common.Application.Messaging;
using Common.Application.Pagination;

namespace SocialService.Application.Challenges.ListAdminChallenges;

public sealed record ListAdminChallengesQuery(PageRequest Page) : IQuery<PagedResult<AdminChallengeResponse>>;
