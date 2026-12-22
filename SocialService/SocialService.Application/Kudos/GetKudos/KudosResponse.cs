using Common.Application.Pagination;

namespace SocialService.Application.Kudos.GetKudos;

public sealed record KudosResponse(int Count, bool HasKudoed, PagedResult<KudoGiverResponse> Users);
