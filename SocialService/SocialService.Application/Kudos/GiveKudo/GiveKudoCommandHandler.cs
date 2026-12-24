using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Kudos.Access;
using SocialService.Application.Notifications;
using SocialService.Application.Users;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Kudos;

namespace SocialService.Application.Kudos.GiveKudo;

internal sealed class GiveKudoCommandHandler(
    ActiveAccountGuard accountGuard,
    FeedAscentAccess ascentAccess,
    IKudoRepository kudoRepository,
    Notifier notifier,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<GiveKudoCommand>
{
    public async Task<Result> Handle(GiveKudoCommand command, CancellationToken cancellationToken)
    {
        Result active = await accountGuard.EnsureActiveAsync(command.GiverId, cancellationToken);
        Result<FeedAscent> ascent = active.IsSuccess
            ? await ascentAccess.EnsureVisibleAsync(command.AscentId, command.GiverId, cancellationToken)
            : Result.Failure<FeedAscent>(active.Error);

        if (ascent.IsFailure)
        {
            return ascent;
        }

        Result<Kudo> kudo = Kudo.Give(new KudoDraft(
            command.AscentId, ascent.Value.UserId, command.GiverId, dateTimeProvider.UtcNow));

        if (kudo.IsSuccess && await kudoRepository.AddIfMissingAsync(kudo.Value, cancellationToken))
        {
            await notifier.KudoReceivedAsync(ascent.Value, command.GiverId, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return kudo;
    }
}
