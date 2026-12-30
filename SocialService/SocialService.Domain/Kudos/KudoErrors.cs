using Common.Domain.Results;

namespace SocialService.Domain.Kudos;

public static class KudoErrors
{
    public static readonly Error OwnAscent =
        Error.Validation("Kudo.OwnAscent", "No puedes dar un kudo a tu propia ascensión.");
}
