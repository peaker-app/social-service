using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Application.Blocks.ListBlocks;
using SocialService.Domain.PushDevices;

namespace SocialService.Application.Users.ExportMySocialData;

internal sealed class ExportMySocialDataQueryHandler(
    IFollowReader followReader,
    IBlockReader blockReader,
    IKudoReader kudoReader,
    ICommentReader commentReader,
    IClubReader clubReader,
    IReportReader reportReader,
    INotificationReader notificationReader,
    ISuggestionReader suggestionReader,
    IChallengeReader challengeReader,
    IPushDeviceRepository pushDeviceRepository)
    : IQueryHandler<ExportMySocialDataQuery, SocialExportResponse>
{
    private static readonly PageRequest Everything = new(PageRequest.MinPage, int.MaxValue);

    public async Task<Result<SocialExportResponse>> Handle(
        ExportMySocialDataQuery query,
        CancellationToken cancellationToken)
    {
        Guid userId = query.UserId;
        FollowExport follows = await followReader.ExportAsync(userId, cancellationToken);
        PagedResult<BlockListItemResponse> blocks = await blockReader.ListBlocksAsync(userId, Everything, cancellationToken);
        SuggestionExport suggestions = await suggestionReader.ExportAsync(userId, cancellationToken);

        return new SocialExportResponse(
            userId,
            follows.Following,
            follows.Followers,
            follows.SentRequests,
            follows.ReceivedRequests,
            blocks.Items,
            await kudoReader.ListGivenByAsync(userId, cancellationToken),
            await commentReader.ListWrittenByAsync(userId, cancellationToken),
            await clubReader.ListMembershipsAsync(userId, cancellationToken),
            await reportReader.ListFiledByAsync(userId, cancellationToken),
            await notificationReader.ListAllAsync(userId, cancellationToken),
            suggestions.Dismissed,
            suggestions.SuggestMe,
            await challengeReader.ListParticipationsAsync(userId, cancellationToken),
            await challengeReader.ListBadgesAsync(userId, cancellationToken),
            [.. (await pushDeviceRepository.ListForUserAsync(userId, cancellationToken)).Select(device =>
                new PushDeviceExportResponse(device.InstallationId, device.Platform.ToString(), device.Locale, device.CreatedAtUtc, device.UpdatedAtUtc))]);
    }
}
