using Common.Domain.Results;

namespace SocialService.Domain.Blocks;

public static class BlockErrors
{
    public static readonly Error Self =
        Error.Validation("Block.Self", "Un montañero no puede bloquearse a sí mismo.");

    public static readonly Error AlreadyExists =
        Error.Conflict("Block.AlreadyExists", "Ya has bloqueado a este montañero.");

    public static readonly Error NotFound =
        Error.NotFound("Block.NotFound", "No has bloqueado a ese montañero.");
}
