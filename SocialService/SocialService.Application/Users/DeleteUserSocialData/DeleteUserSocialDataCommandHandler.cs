using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;
using SocialService.Domain.Blocks;
using SocialService.Domain.Challenges;
using SocialService.Domain.Clubs;
using SocialService.Domain.Comments;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Follows;
using SocialService.Domain.Kudos;
using SocialService.Domain.Moderation;
using SocialService.Domain.Notifications;
using SocialService.Domain.Profiles;
using SocialService.Domain.PushDevices;
using SocialService.Domain.Suggestions;

namespace SocialService.Application.Users.DeleteUserSocialData;

internal sealed class DeleteUserSocialDataCommandHandler(
    IDeletedUserRepository deletedUserRepository,
    ISocialProfileRepository profileRepository,
    IFollowRepository followRepository,
    IBlockRepository blockRepository,
    IFeedAscentRepository feedAscentRepository,
    IKudoRepository kudoRepository,
    ICommentRepository commentRepository,
    IClubRepository clubRepository,
    IReportRepository reportRepository,
    INotificationRepository notificationRepository,
    ISuggestionDismissalRepository dismissalRepository,
    ISuggestionOptOutRepository optOutRepository,
    IChallengeParticipationRepository participationRepository,
    IChallengeBadgeRepository badgeRepository,
    IPushDeviceRepository pushDeviceRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<DeleteUserSocialDataCommand>
{
    public async Task<Result> Handle(DeleteUserSocialDataCommand command, CancellationToken cancellationToken)
    {
        await MarkDeletedAsync(command.UserId, cancellationToken);
        await RemoveProfileAsync(command.UserId, cancellationToken);
        await RemoveFollowsAsync(command.UserId, cancellationToken);
        await RemoveBlocksAsync(command.UserId, cancellationToken);
        await TombstoneFeedAscentsAsync(command.UserId, cancellationToken);
        await RemoveTagsAsync(command.UserId, cancellationToken);
        await RemoveGivenKudosAsync(command.UserId, cancellationToken);
        await RemoveWrittenCommentsAsync(command.UserId, cancellationToken);
        await LeaveClubsAsync(command.UserId, cancellationToken);
        await ForgetReporterAsync(command.UserId, cancellationToken);
        await RemoveNotificationsAsync(command.UserId, cancellationToken);
        await RemoveSuggestionDataAsync(command.UserId, cancellationToken);
        await RemoveChallengeDataAsync(command.UserId, cancellationToken);
        await RemovePushDevicesAsync(command.UserId, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private async Task RemovePushDevicesAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (PushDevice device in await pushDeviceRepository.ListForUserAsync(userId, cancellationToken))
        {
            pushDeviceRepository.Remove(device);
        }
    }

    private async Task MarkDeletedAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (await deletedUserRepository.GetByUserIdAsync(userId, cancellationToken) is null)
        {
            deletedUserRepository.Add(DeletedUser.Project(userId, dateTimeProvider.UtcNow));
        }
    }

    private async Task RemoveProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        SocialProfile? profile = await profileRepository.GetByUserIdAsync(userId, cancellationToken);

        if (profile is not null)
        {
            profileRepository.Remove(profile);
        }
    }

    private async Task RemoveBlocksAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (Block block in await blockRepository.ListInvolvingAsync(userId, cancellationToken))
        {
            blockRepository.Remove(block);
        }
    }

    private async Task RemoveGivenKudosAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (Kudo kudo in await kudoRepository.ListGivenByAsync(userId, cancellationToken))
        {
            kudoRepository.Remove(kudo);
        }
    }

    private async Task LeaveClubsAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (Club club in await clubRepository.ListWithMembershipOfAsync(userId, cancellationToken))
        {
            if (club.ForgetMember(userId))
            {
                club.PrepareRemoval();
                clubRepository.Remove(club);
            }
        }
    }

    private async Task RemoveWrittenCommentsAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (Comment comment in await commentRepository.ListWrittenByAsync(userId, cancellationToken))
        {
            commentRepository.Remove(comment);
        }
    }

    private async Task TombstoneFeedAscentsAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (FeedAscent ascent in await feedAscentRepository.ListByUserAsync(userId, cancellationToken))
        {
            ascent.MarkDeleted();
        }
    }

    private async Task RemoveTagsAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (FeedAscent ascent in await feedAscentRepository.ListTaggingAsync(userId, cancellationToken))
        {
            ascent.RemoveCompanion(userId);
        }
    }

    private async Task RemoveFollowsAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (Follow follow in await followRepository.ListInvolvingAsync(userId, cancellationToken))
        {
            followRepository.Remove(follow);
        }
    }

    private async Task ForgetReporterAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (Report report in await reportRepository.ListFiledByAsync(userId, cancellationToken))
        {
            report.ForgetReporter();
        }
    }

    private async Task RemoveNotificationsAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (Notification notification in await notificationRepository.ListForRecipientAsync(userId, cancellationToken))
        {
            notificationRepository.Remove(notification);
        }

        foreach (Notification notification in await notificationRepository.ListCausedByAsync(userId, cancellationToken))
        {
            notificationRepository.Remove(notification);
        }
    }

    private async Task RemoveChallengeDataAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (ChallengeParticipation participation in await participationRepository.ListForUserAsync(userId, cancellationToken))
        {
            participationRepository.Remove(participation);
        }

        foreach (ChallengeBadge badge in await badgeRepository.ListForUserAsync(userId, cancellationToken))
        {
            badgeRepository.Remove(badge);
        }
    }

    private async Task RemoveSuggestionDataAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (SuggestionDismissal dismissal in await dismissalRepository.ListInvolvingAsync(userId, cancellationToken))
        {
            dismissalRepository.Remove(dismissal);
        }

        if (await optOutRepository.GetAsync(userId, cancellationToken) is SuggestionOptOut optOut)
        {
            optOutRepository.Remove(optOut);
        }
    }
}
