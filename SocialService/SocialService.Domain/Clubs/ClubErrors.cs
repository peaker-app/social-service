using Common.Domain.Results;

namespace SocialService.Domain.Clubs;

public static class ClubErrors
{
    public static readonly Error NameInvalid =
        Error.Validation("Club.NameInvalid", $"El nombre del club debe tener entre {Club.MinNameLength} y {Club.MaxNameLength} caracteres.");

    public static readonly Error SlugInvalid =
        Error.Validation("Club.SlugInvalid", $"La dirección del club debe tener entre {ClubSlug.MinLength} y {ClubSlug.MaxLength} caracteres, en minúsculas, números y guiones.");

    public static readonly Error DescriptionTooLong =
        Error.Validation("Club.DescriptionTooLong", $"La descripción no puede superar {Club.MaxDescriptionLength} caracteres.");

    public static readonly Error PrivateRequiresRequest =
        Error.Validation("Club.PrivateRequiresRequest", "Un club privado solo admite entrar por solicitud o invitación.");

    public static readonly Error NotFound =
        Error.NotFound("Club.NotFound", "No existe ningún club que puedas ver o gestionar con ese identificador.");

    public static readonly Error NameTaken =
        Error.Conflict("Club.NameTaken", "Ya existe un club con ese nombre.");

    public static readonly Error SlugTaken =
        Error.Conflict("Club.SlugTaken", "Ya existe un club con esa dirección.");

    public static readonly Error RoleInvalid =
        Error.Validation("Club.RoleInvalid", "El rol solo puede ser Admin o Member; la propiedad se transfiere aparte.");

    public static readonly Error MemberNotFound =
        Error.NotFound("Club.MemberNotFound", "No hay ningún miembro del club que puedas gestionar con ese identificador.");

    public static readonly Error RequestNotFound =
        Error.NotFound("Club.RequestNotFound", "No hay ninguna solicitud pendiente de ese montañero.");

    public static readonly Error InvitationNotFound =
        Error.NotFound("Club.InvitationNotFound", "No tienes ninguna invitación pendiente de ese club.");

    public static readonly Error AlreadyMember =
        Error.Conflict("Club.AlreadyMember", "Ya eres miembro de este club o tienes una solicitud o invitación pendiente.");

    public static readonly Error OwnerCannotLeave =
        Error.Conflict("Club.OwnerCannotLeave", "El owner no puede abandonar el club sin transferir antes la propiedad.");

    public static readonly Error JoinNotAllowed =
        Error.Forbidden("Club.JoinNotAllowed", "No puedes unirte a este club.");

    public static readonly Error AvatarTooLarge =
        Error.Validation("Club.AvatarTooLarge", $"La imagen supera el tamaño máximo de {ClubAvatarConstraints.MaxSizeBytes / (1024 * 1024)} MB.");

    public static readonly Error AvatarFormatNotSupported =
        Error.Validation("Club.AvatarFormatNotSupported", "El formato de imagen no está soportado. Usa JPEG, PNG o WebP.");

    public static readonly Error AvatarUploadFailed =
        Error.Failure("Club.AvatarUploadFailed", "No se pudo almacenar la imagen. Inténtalo de nuevo más tarde.");

    public static readonly Error OwnedLimitReached =
        Error.Conflict("Club.OwnedLimitReached", $"Has alcanzado el máximo de {Club.MaxCreatedPerUser} clubes creados.");
}
