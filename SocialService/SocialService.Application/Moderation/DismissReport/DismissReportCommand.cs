using Common.Application.Messaging;

namespace SocialService.Application.Moderation.DismissReport;

public sealed record DismissReportCommand(Guid ReportId, Guid AdminId) : ICommand;
