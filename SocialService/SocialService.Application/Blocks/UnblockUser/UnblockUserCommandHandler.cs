using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Users;
using SocialService.Domain.Blocks;

namespace SocialService.Application.Blocks.UnblockUser;

internal sealed class UnblockUserCommandHandler(
    ActiveAccountGuard accountGuard,
    IBlockRepository blockRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<UnblockUserCommand>
{
    public async Task<Result> Handle(UnblockUserCommand command, CancellationToken cancellationToken)
    {
        Result active = await accountGuard.EnsureActiveAsync(command.BlockerId, cancellationToken);

        if (active.IsFailure)
        {
            return active;
        }

        Block? block = await blockRepository.GetAsync(command.BlockerId, command.BlockedId, cancellationToken);

        if (block is null)
        {
            return Result.Failure(BlockErrors.NotFound);
        }

        blockRepository.Remove(block);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
