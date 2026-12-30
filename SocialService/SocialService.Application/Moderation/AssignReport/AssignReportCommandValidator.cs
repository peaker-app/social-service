using FluentValidation;

namespace SocialService.Application.Moderation.AssignReport;

internal sealed class AssignReportCommandValidator : AbstractValidator<AssignReportCommand>
{
    public AssignReportCommandValidator()
    {
        RuleFor(command => command.ReportId).NotEmpty();
        RuleFor(command => command.AdminId).NotEmpty();
    }
}
