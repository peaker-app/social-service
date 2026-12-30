using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Application.Users;
using SocialService.Domain.Blocks;
using SocialService.Domain.Common;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;

namespace SocialService.Application.Blocks.BlockUser;

internal sealed class BlockUserCommandHandler(
    ActiveAccountGuard accountGuard,
    ISocialProfileRepository profileRepository,
    IBlockRepository blockRepository,
    IFollowRepository followRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<BlockUserCommand, BlockResponse>
{
    public async Task<Result<BlockResponse>> Handle(BlockUserCommand command, CancellationToken cancellationToken)
    {
        Result allowed = await EnsureCanBlockAsync(command, cancellationToken);

        if (allowed.IsFailure)
        {
            return Result.Failure<BlockResponse>(allowed.Error);
        }

        Result<Block> block = Block.Create(command.BlockerId, command.BlockedId, dateTimeProvider.UtcNow);

        return block.IsFailure
            ? Result.Failure<BlockResponse>(block.Error)
            : await PersistAsync(block.Value, cancellationToken);
    }

    private async Task<Result> EnsureCanBlockAsync(BlockUserCommand command, CancellationToken cancellationToken)
    {
        Result active = await accountGuard.EnsureActiveAsync(command.BlockerId, cancellationToken);

        if (active.IsFailure)
        {
            return active;
        }

        if (await profileRepository.GetByUserIdAsync(command.BlockedId, cancellationToken) is null or { IsHidden: true })
        {
            return Result.Failure(SocialErrors.UserNotFound);
        }

        return await blockRepository.GetAsync(command.BlockerId, command.BlockedId, cancellationToken) is null
            ? Result.Success()
            : Result.Failure(BlockErrors.AlreadyExists);
    }

    private async Task<Result<BlockResponse>> PersistAsync(Block block, CancellationToken cancellationToken)
    {
        foreach (Follow follow in await followRepository.ListBetweenAsync(block.BlockerId, block.BlockedId, cancellationToken))
        {
            followRepository.Remove(follow);
        }

        blockRepository.Add(block);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new BlockResponse(block.BlockedId, block.BlockedAtUtc);
    }
}
