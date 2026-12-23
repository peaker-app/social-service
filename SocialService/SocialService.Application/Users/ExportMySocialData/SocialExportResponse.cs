using SocialService.Application.Blocks.ListBlocks;
using SocialService.Application.Follows.ListFollowers;
using SocialService.Application.Notifications.GetMyNotifications;

namespace SocialService.Application.Users.ExportMySocialData;

public sealed record SocialExportResponse(
    Guid UserId,
    IReadOnlyList<FollowListItemResponse> Following,
    IReadOnlyList<FollowListItemResponse> Followers,
    IReadOnlyList<FollowListItemResponse> SentRequests,
    IReadOnlyList<FollowListItemResponse> ReceivedRequests,
    IReadOnlyList<BlockListItemResponse> Blocks,
    IReadOnlyList<GivenKudoResponse> Kudos,
    IReadOnlyList<WrittenCommentResponse> Comments,
    IReadOnlyList<ClubMembershipExportResponse> ClubMemberships,
    IReadOnlyList<FiledReportResponse> Reports,
    IReadOnlyList<NotificationResponse> ModerationDecisions);
