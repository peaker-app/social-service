using Common.Domain.Results;
using FluentAssertions;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Moderation;
using SocialService.Domain.Moderation.Events;
using SocialService.Domain.Notifications;
using SocialService.Domain.Profiles;
using Xunit;
using SocialService.Domain.Common;

namespace SocialService.Domain.UnitTests.Moderation;

public sealed class ModerationActionTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Record_AHide_KeepsTheTraceAndAnnouncesIt()
    {
        ModerationActionDraft draft = Draft("  Contenido ofensivo  ");

        ModerationAction action = ModerationAction.Record(ModerationActionType.Hide, draft).Value;

        action.Should().BeEquivalentTo(new
        {
            Action = ModerationActionType.Hide,
            TargetType = draft.Target.Type,
            TargetId = draft.Target.Id,
            TargetOwnerId = draft.TargetOwnerId,
            Statement = "Contenido ofensivo",
            draft.ActorId,
            draft.ReportId,
            OccurredAtUtc = Now
        });
        action.DomainEvents.Should().ContainSingle().Which.Should().Be(new ContentModeratedDomainEvent(
            action.Id, ModerationActionType.Hide, draft.Target.Type, draft.Target.Id, draft.TargetOwnerId));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Record_WithoutStatement_ReturnsStatementRequired(string statement)
    {
        Result<ModerationAction> action = ModerationAction.Record(ModerationActionType.Hide, Draft(statement));

        action.Error.Should().Be(ModerationErrors.StatementRequired);
    }

    [Fact]
    public void Record_WithTooLongStatement_ReturnsStatementTooLong()
    {
        Result<ModerationAction> action = ModerationAction.Record(
            ModerationActionType.Restore, Draft(new string('x', ModerationAction.MaxStatementLength + 1)));

        action.Error.Should().Be(ModerationErrors.StatementTooLong);
    }

    [Fact]
    public void ModerationDecision_IsForTheOwnerWithoutActor()
    {
        Guid owner = Guid.CreateVersion7();
        Guid actionId = Guid.CreateVersion7();

        Notification notification = Notification.ModerationDecision(owner, actionId, "{\"a\":1}");

        notification.Should().BeEquivalentTo(new
        {
            RecipientId = owner,
            Type = NotificationType.ModerationDecision,
            ActorId = (Guid?)null,
            SubjectType = NotificationSubjectType.ModerationAction,
            SubjectId = actionId,
            Payload = "{\"a\":1}",
            ReadAtUtc = (DateTime?)null
        });
    }

    [Fact]
    public void FeedAscent_HideAndRestore_TogglesItsListability()
    {
        FeedAscent ascent = FeedAscent.FromRegistration(new FeedAscentRegistration(
            new FeedAscentChange(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
                new DateOnly(2026, 7, 1), FeedVisibility.Public, Now),
            new FeedPeak(Guid.CreateVersion7(), "Aneto", 3404),
            Now));

        ascent.Hide();
        bool hiddenIsListable = ascent.IsListable;
        ascent.Restore();

        hiddenIsListable.Should().BeFalse();
        ascent.IsListable.Should().BeTrue();
    }

    [Fact]
    public void SocialProfile_Hidden_IsOnlyVisibleToItsOwner()
    {
        Guid owner = Guid.CreateVersion7();
        SocialProfile profile = SocialProfile.Project(owner, ProfileVisibility.Public, Now);

        profile.Hide();

        profile.IsVisibleTo(owner).Should().BeTrue();
        profile.IsVisibleTo(Guid.CreateVersion7()).Should().BeFalse();
        profile.IsVisibleTo(null).Should().BeFalse();
    }

    [Fact]
    public void SocialProfile_Restored_IsVisibleAgain()
    {
        SocialProfile profile = SocialProfile.Project(Guid.CreateVersion7(), ProfileVisibility.Private, Now);
        profile.Hide();

        profile.Restore();

        profile.IsHidden.Should().BeFalse();
        profile.IsVisibleTo(null).Should().BeTrue();
    }

    [Theory]
    [InlineData("Spam", true)]
    [InlineData("spam", false)]
    [InlineData("3", false)]
    [InlineData(null, false)]
    public void EnumCatalog_AcceptsOnlyExactNames(string? value, bool expected)
    {
        EnumCatalog.IsDefined<ReportReason>(value).Should().Be(expected);
    }

    [Fact]
    public void EnumCatalog_ParseOfAnUnknownName_Throws()
    {
        Action parse = () => EnumCatalog.Parse<ReportReason>("Nope");

        parse.Should().Throw<ArgumentException>();
    }

    private static ModerationActionDraft Draft(string statement) =>
        new(
            new ModerationTarget(ModerationTargetType.Ascent, Guid.CreateVersion7()),
            Guid.CreateVersion7(),
            ReportReason.HateSpeech,
            statement,
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            Now);
}
