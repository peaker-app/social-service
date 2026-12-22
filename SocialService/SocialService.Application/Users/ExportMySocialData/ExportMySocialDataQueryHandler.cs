using Common.Application.Messaging;
using Common.Domain.Results;

namespace SocialService.Application.Users.ExportMySocialData;

internal sealed class ExportMySocialDataQueryHandler : IQueryHandler<ExportMySocialDataQuery, SocialExportResponse>
{
    public Task<Result<SocialExportResponse>> Handle(
        ExportMySocialDataQuery query,
        CancellationToken cancellationToken) =>
        Task.FromResult(Result.Success(new SocialExportResponse(query.UserId)));
}
