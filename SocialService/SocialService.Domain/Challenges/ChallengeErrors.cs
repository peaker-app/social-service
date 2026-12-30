using Common.Domain.Results;

namespace SocialService.Domain.Challenges;

public static class ChallengeErrors
{
    public static readonly Error MonthInvalid =
        Error.Validation("Challenge.MonthInvalid", "El mes del reto debe estar entre 1 y 12.");

    public static readonly Error KindInvalid =
        Error.Validation("Challenge.KindInvalid", "El tipo de reto debe ser Ascents, DistinctPeaks, PeaksAboveAltitude o NewPeaks.");

    public static readonly Error MonthInPast =
        Error.Validation("Challenge.MonthInPast", "Solo se publican retos para el mes en curso o uno futuro.");

    public static readonly Error TargetOutOfRange =
        Error.Validation(
            "Challenge.TargetOutOfRange",
            $"El objetivo debe estar entre {Challenge.MinTarget} y {Challenge.MaxTarget}.");

    public static readonly Error AltitudeRequired =
        Error.Validation(
            "Challenge.AltitudeRequired",
            "La altitud mínima se indica solo y siempre en los retos de picos por encima de una altitud.");

    public static readonly Error AltitudeOutOfRange =
        Error.Validation(
            "Challenge.AltitudeOutOfRange",
            $"La altitud mínima debe estar entre {Challenge.MinAltitudeMeters} y {Challenge.MaxAltitudeMeters} m.");

    public static readonly Error MonthFull =
        Error.Conflict("Challenge.MonthFull", $"Ya hay {Challenge.MaxPerMonth} retos publicados ese mes.");

    public static readonly Error AlreadyStarted =
        Error.Conflict("Challenge.AlreadyStarted", "El objetivo solo se cambia antes de que empiece el mes del reto.");

    public static readonly Error AlreadyJoined =
        Error.Conflict("Challenge.AlreadyJoined", "Ya estás apuntado a este reto.");

    public static readonly Error NotFound =
        Error.NotFound("Challenge.NotFound", "No existe ningún reto disponible con ese identificador.");
}
