using SocialService.Application.Moderation.FileReport;

namespace SocialService.API.Requests;

public sealed record FileReportRequest(string? TargetType, Guid TargetId, Guid? AscentId, string? Reason, string? Details)
{
    public FileReportCommand ToCommand(Guid reporterId) =>
        new(reporterId, new ReportInput(TargetType, TargetId, AscentId, Reason, Details));
}
