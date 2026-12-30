using Common.Application.Pagination;
using SocialService.Application.Kudos.GetKudos;
using SocialService.Application.Users.ExportMySocialData;

namespace SocialService.Application.Abstractions;

public interface IKudoReader
{
    Task<PagedResult<KudoGiverResponse>> ListGiversAsync(KudoListRequest request, CancellationToken cancellationToken);

    Task<bool> HasGivenAsync(Guid ascentId, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<GivenKudoResponse>> ListGivenByAsync(Guid userId, CancellationToken cancellationToken);
}
