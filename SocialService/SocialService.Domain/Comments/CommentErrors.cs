using Common.Domain.Results;

namespace SocialService.Domain.Comments;

public static class CommentErrors
{
    public static readonly Error BodyEmpty =
        Error.Validation("Comment.BodyEmpty", "El comentario no puede estar vacío.");

    public static readonly Error BodyTooLong =
        Error.Validation("Comment.BodyTooLong", $"El comentario no puede superar {Comment.MaxBodyLength} caracteres.");

    public static readonly Error NotFound =
        Error.NotFound("Comment.NotFound", "No existe ningún comentario que puedas modificar con ese identificador.");

    public static readonly Error Hidden =
        Error.Conflict("Comment.Hidden", "Un comentario oculto por moderación no se puede editar.");

    public static readonly Error RateLimited =
        Error.TooManyRequests("Comment.RateLimited", $"Has alcanzado el máximo de {Comment.MaxPerMinute} comentarios por minuto.");
}
