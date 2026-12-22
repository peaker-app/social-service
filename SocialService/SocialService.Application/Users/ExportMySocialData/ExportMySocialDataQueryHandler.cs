using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Abstractions;

namespace SocialService.Application.Users.ExportMySocialData;

internal sealed class ExportMySocialDataQueryHandler(IFollowReader reader)
    : IQueryHandler<ExportMySocialDataQuery, SocialExportResponse>
{
    public async Task<Result<SocialExportResponse>> Handle(
        ExportMySocialDataQuery query,
        CancellationToken cancellationToken) =>
        await reader.ExportAsync(query.UserId, cancellationToken);
}
