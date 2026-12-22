using Common.Domain.Results;

namespace SocialService.Domain.Common;

public static class SocialErrors
{
    public static readonly Error UserNotFound =
        Error.NotFound("Social.UserNotFound", "No existe ningún montañero visible con ese identificador.");

    public static readonly Error RelationshipBatchInvalid =
        Error.Validation(
            "Social.RelationshipBatchInvalid",
            $"El lote de relaciones debe tener entre 1 y {RelationshipBatch.MaxOwners} propietarios.");

    public static readonly Error AscentNotFound =
        Error.NotFound("Social.AscentNotFound", "No existe ninguna ascensión visible con ese identificador.");

    public static readonly Error FeedCursorInvalid =
        Error.Validation("Feed.CursorInvalid", "El cursor del feed no es válido. Vuelve a cargar desde el principio.");

    public static readonly Error FeedSizeOutOfRange =
        Error.Validation("Feed.SizeOutOfRange", "El tamaño de página del feed debe estar entre 1 y 50.");

    public static readonly Error AccountDeleted =
        Error.Forbidden("Social.AccountDeleted", "La cuenta se ha dado de baja y ya no puede operar.");
}
