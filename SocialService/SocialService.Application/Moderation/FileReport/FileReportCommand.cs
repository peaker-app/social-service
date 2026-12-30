using Common.Application.Messaging;

namespace SocialService.Application.Moderation.FileReport;

public sealed record FileReportCommand(Guid ReporterId, ReportInput Input) : ICommand<ReportFiledResponse>;
