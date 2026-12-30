using Common.Application.Messaging;

namespace SocialService.Application.Moderation.AssignReport;

public sealed record AssignReportCommand(Guid ReportId, Guid AdminId) : ICommand;
