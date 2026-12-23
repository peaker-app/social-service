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

    public static readonly Error OwnedLimitReached =
        Error.Conflict("Club.OwnedLimitReached", $"Has alcanzado el máximo de {Club.MaxCreatedPerUser} clubes creados.");
}
