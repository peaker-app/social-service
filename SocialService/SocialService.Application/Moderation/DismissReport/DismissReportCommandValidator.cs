using FluentValidation;

namespace SocialService.Application.Moderation.DismissReport;

internal sealed class DismissReportCommandValidator : AbstractValidator<DismissReportCommand>
{
    public DismissReportCommandValidator()
    {
        RuleFor(command => command.ReportId).NotEmpty();
        RuleFor(command => command.AdminId).NotEmpty();
    }
}
