using Common.Domain.Results;

namespace SocialService.Domain.Moderation;

public static class ModerationErrors
{
    public static readonly Error StatementRequired =
        Error.Validation("Moderation.StatementRequired", "La decisión necesita una explicación para el afectado.");

    public static readonly Error StatementTooLong =
        Error.Validation(
            "Moderation.StatementTooLong",
            $"La explicación no puede superar {ModerationAction.MaxStatementLength} caracteres.");

    public static readonly Error TargetMismatch =
        Error.Validation("Moderation.TargetMismatch", "La denuncia se refiere a otro contenido.");

    public static readonly Error StatusInvalid =
        Error.Validation("Moderation.StatusInvalid", "El estado no es Open, InReview ni Resolved.");

    public static readonly Error TargetNotFound =
        Error.NotFound("Moderation.TargetNotFound", "No existe ningún contenido moderable con ese identificador.");

    public static readonly Error ReportNotFound =
        Error.NotFound("Moderation.ReportNotFound", "No existe ninguna denuncia con ese identificador.");

    public static readonly Error ReportResolved =
        Error.Conflict("Moderation.ReportResolved", "La denuncia ya está resuelta.");
}
