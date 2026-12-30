using Common.Domain.Results;

namespace SocialService.Domain.Moderation;

public static class ReportErrors
{
    public static readonly Error DetailsTooLong =
        Error.Validation("Report.DetailsTooLong", $"El detalle de la denuncia no puede superar {Report.MaxDetailsLength} caracteres.");

    public static readonly Error OwnContent =
        Error.Validation("Report.OwnContent", "No puedes denunciar tu propio contenido.");

    public static readonly Error TargetNotFound =
        Error.NotFound("Report.TargetNotFound", "No existe ningún contenido visible con ese identificador.");

    public static readonly Error AlreadyFiled =
        Error.Conflict("Report.AlreadyFiled", "Ya has denunciado este contenido.");

    public static readonly Error RateLimited =
        Error.TooManyRequests("Report.RateLimited", $"Has alcanzado el máximo de {Report.MaxPerHour} denuncias por hora.");
}
