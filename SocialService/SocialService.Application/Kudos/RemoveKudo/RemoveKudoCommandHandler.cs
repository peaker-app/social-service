using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Kudos.Access;
using SocialService.Application.Users;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Kudos;

namespace SocialService.Application.Kudos.RemoveKudo;

internal sealed class RemoveKudoCommandHandler(
    ActiveAccountGuard accountGuard,
    FeedAscentAccess ascentAccess,
    IKudoRepository kudoRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<RemoveKudoCommand>
{
    public async Task<Result> Handle(RemoveKudoCommand command, CancellationToken cancellationToken)
    {
        Result active = await accountGuard.EnsureActiveAsync(command.GiverId, cancellationToken);

        if (active.IsFailure)
        {
            return active;
        }

        Result<FeedAscent> ascent = await ascentAccess.EnsureVisibleAsync(command.AscentId, command.GiverId, cancellationToken);

        if (ascent.IsFailure)
        {
            return ascent;
        }

        Kudo? kudo = await kudoRepository.GetAsync(command.AscentId, command.GiverId, cancellationToken);

        if (kudo is not null)
        {
            kudoRepository.Remove(kudo);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
