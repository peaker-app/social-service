using Common.Application.Messaging;

namespace SocialService.Application.Users.ExportMySocialData;

public sealed record ExportMySocialDataQuery(Guid UserId) : IQuery<SocialExportResponse>;
