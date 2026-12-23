using Common.Application.Messaging;
using Common.Application.Pagination;
using Common.Domain.Results;
using SocialService.Application.Abstractions;
using SocialService.Application.Blocks.ListBlocks;
using SocialService.Application.Notifications.GetMyNotifications;

namespace SocialService.Application.Users.ExportMySocialData;

internal sealed class ExportMySocialDataQueryHandler(
    IFollowReader followReader,
    IBlockReader blockReader,
    IKudoReader kudoReader,
    ICommentReader commentReader,
    IClubReader clubReader,
    IReportReader reportReader,
    INotificationReader notificationReader)
    : IQueryHandler<ExportMySocialDataQuery, SocialExportResponse>
{
    private static readonly PageRequest Everything = new(PageRequest.MinPage, int.MaxValue);

    public async Task<Result<SocialExportResponse>> Handle(
        ExportMySocialDataQuery query,
        CancellationToken cancellationToken)
    {
        FollowExport follows = await followReader.ExportAsync(query.UserId, cancellationToken);
        PagedResult<BlockListItemResponse> blocks =
            await blockReader.ListBlocksAsync(query.UserId, Everything, cancellationToken);
        IReadOnlyList<GivenKudoResponse> kudos = await kudoReader.ListGivenByAsync(query.UserId, cancellationToken);
        IReadOnlyList<WrittenCommentResponse> comments = await commentReader.ListWrittenByAsync(query.UserId, cancellationToken);
        IReadOnlyList<ClubMembershipExportResponse> clubs = await clubReader.ListMembershipsAsync(query.UserId, cancellationToken);
        IReadOnlyList<FiledReportResponse> reports = await reportReader.ListFiledByAsync(query.UserId, cancellationToken);
        IReadOnlyList<NotificationResponse> decisions =
            await notificationReader.ListAllAsync(query.UserId, cancellationToken);

        return new SocialExportResponse(
            query.UserId,
            follows.Following,
            follows.Followers,
            follows.SentRequests,
            follows.ReceivedRequests,
            blocks.Items,
            kudos,
            comments,
            clubs,
            reports,
            decisions);
    }
}
