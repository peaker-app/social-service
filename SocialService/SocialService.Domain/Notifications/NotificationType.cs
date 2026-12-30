namespace SocialService.Domain.Notifications;

public enum NotificationType
{
    ModerationDecision = 0,
    FollowRequested = 1,
    NewFollower = 2,
    FollowAccepted = 3,
    KudoReceived = 4,
    CommentReceived = 5,
    ClubJoinRequested = 6,
    ClubInvitation = 7,
    CompanionTagged = 8,
    ChallengeCompleted = 9
}
