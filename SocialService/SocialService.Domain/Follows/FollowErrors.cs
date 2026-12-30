using Common.Domain.Results;

namespace SocialService.Domain.Follows;

public static class FollowErrors
{
    public static readonly Error SelfFollow =
        Error.Validation("Follow.SelfFollow", "Un montañero no puede seguirse a sí mismo.");

    public static readonly Error AlreadyExists =
        Error.Conflict("Follow.AlreadyExists", "Ya sigues a este montañero o ya le has enviado una solicitud.");

    public static readonly Error PendingLimitReached =
        Error.Conflict(
            "Follow.PendingLimitReached",
            $"No puedes tener más de {Follow.MaxPendingRequestsSent} solicitudes de seguimiento pendientes.");

    public static readonly Error NotFound =
        Error.NotFound("Follow.NotFound", "No existe esa relación de seguimiento.");

    public static readonly Error RequestNotFound =
        Error.NotFound("Follow.RequestNotFound", "No existe esa solicitud de seguimiento.");
}
