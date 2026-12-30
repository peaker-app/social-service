using System.Linq.Expressions;
using SocialService.Domain.Clubs;
using SocialService.Domain.Comments;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Follows;
using SocialService.Domain.Notifications;
using SocialService.Domain.Profiles;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal sealed class NotificationVisibility(SocialDbContext context)
{
    public Expression<Func<Notification, bool>> Shown() =>
        ExpressionUnion.AnyOf(
            notification => notification.Type == NotificationType.ModerationDecision,
            BadgeStillThere(),
            ExpressionUnion.AllOf(ActorStillReachable(), OriginStillThere()));

    private Expression<Func<Notification, bool>> BadgeStillThere() =>
        notification => notification.Type == NotificationType.ChallengeCompleted
            && context.ChallengeBadges.Any(badge => badge.ChallengeId == notification.SubjectId && badge.UserId == notification.RecipientId);

    private Expression<Func<Notification, bool>> ActorStillReachable() =>
        notification => notification.ActorId != null
            && !context.Blocks.Any(block =>
                (block.BlockerId == notification.ActorId && block.BlockedId == notification.RecipientId)
                || (block.BlockerId == notification.RecipientId && block.BlockedId == notification.ActorId))
            && !context.Profiles.Any(profile =>
                profile.Id == notification.ActorId && profile.ModerationStatus == ProfileModerationStatus.Hidden);

    private Expression<Func<Notification, bool>> OriginStillThere() =>
        ExpressionUnion.AnyOf(
            FollowRequestPending(),
            FollowStillAccepted(),
            KudoStillThere(),
            CommentStillThere(),
            JoinRequestPending(),
            InvitationPending(),
            CompanionStillTagged());

    private Expression<Func<Notification, bool>> FollowRequestPending() =>
        notification => notification.Type == NotificationType.FollowRequested
            && context.Follows.Any(follow => follow.FollowerId == notification.ActorId
                && follow.FolloweeId == notification.RecipientId
                && follow.Status == FollowStatus.Pending);

    private Expression<Func<Notification, bool>> FollowStillAccepted() =>
        notification => (notification.Type == NotificationType.NewFollower
                && context.Follows.Any(follow => follow.FollowerId == notification.ActorId
                    && follow.FolloweeId == notification.RecipientId
                    && follow.Status == FollowStatus.Accepted))
            || (notification.Type == NotificationType.FollowAccepted
                && context.Follows.Any(follow => follow.FollowerId == notification.RecipientId
                    && follow.FolloweeId == notification.ActorId
                    && follow.Status == FollowStatus.Accepted));

    private Expression<Func<Notification, bool>> KudoStillThere() =>
        notification => notification.Type == NotificationType.KudoReceived
            && context.Kudos.Any(kudo => kudo.AscentId == notification.SubjectId && kudo.UserId == notification.ActorId)
            && context.FeedAscents.Any(ascent => ascent.Id == notification.SubjectId
                && !ascent.IsDeleted
                && ascent.ModerationStatus == FeedModerationStatus.Visible
                && ascent.Visibility != FeedVisibility.Private);

    private Expression<Func<Notification, bool>> CommentStillThere() =>
        notification => notification.Type == NotificationType.CommentReceived
            && context.Comments.Any(comment => comment.Id == notification.SubjectId
                && comment.ModerationStatus == CommentModerationStatus.Visible
                && context.FeedAscents.Any(ascent => ascent.Id == comment.AscentId
                    && !ascent.IsDeleted
                    && ascent.ModerationStatus == FeedModerationStatus.Visible
                    && ascent.Visibility != FeedVisibility.Private));

    private Expression<Func<Notification, bool>> CompanionStillTagged() =>
        notification => notification.Type == NotificationType.CompanionTagged
            && context.FeedAscents.Any(ascent => ascent.Id == notification.SubjectId
                && !ascent.IsDeleted
                && ascent.ModerationStatus == FeedModerationStatus.Visible
                && ascent.Visibility != FeedVisibility.Private
                && ascent.UserId == notification.ActorId
                && ascent.Companions.Any(companion => companion.UserId == notification.RecipientId));

    private Expression<Func<Notification, bool>> JoinRequestPending() =>
        notification => notification.Type == NotificationType.ClubJoinRequested
            && context.Set<ClubMembership>().Any(membership => membership.ClubId == notification.SubjectId
                && membership.UserId == notification.ActorId
                && membership.Status == ClubMembershipStatus.Requested)
            && context.Set<ClubMembership>().Any(membership => membership.ClubId == notification.SubjectId
                && membership.UserId == notification.RecipientId
                && membership.Status == ClubMembershipStatus.Active
                && (membership.Role == ClubRole.Owner || membership.Role == ClubRole.Admin));

    private Expression<Func<Notification, bool>> InvitationPending() =>
        notification => notification.Type == NotificationType.ClubInvitation
            && context.Set<ClubMembership>().Any(membership => membership.ClubId == notification.SubjectId
                && membership.UserId == notification.RecipientId
                && membership.Status == ClubMembershipStatus.Invited)
            && context.Clubs.Any(club => club.Id == notification.SubjectId && club.ModerationStatus == ClubModerationStatus.Visible);
}
