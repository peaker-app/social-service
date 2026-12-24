using SocialService.Application.Notifications;
using SocialService.Domain.Notifications;
using Common.Application.Abstractions;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.Comments;
using SocialService.Application.Comments.AddComment;
using SocialService.Application.Comments.DeleteComment;
using SocialService.Application.Comments.EditComment;
using SocialService.Application.Kudos.Access;
using SocialService.Application.Users;
using SocialService.Domain.Common;
using SocialService.Domain.Blocks;
using SocialService.Domain.Comments;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.Application.UnitTests.Comments;

public sealed class CommentHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Owner = Guid.CreateVersion7();
    private static readonly Guid Stranger = Guid.CreateVersion7();

    private readonly IDeletedUserRepository _deletedUsers = Substitute.For<IDeletedUserRepository>();
    private readonly IFeedAscentRepository _feedAscents = Substitute.For<IFeedAscentRepository>();
    private readonly ISocialProfileRepository _profiles = Substitute.For<ISocialProfileRepository>();
    private readonly IFollowRepository _follows = Substitute.For<IFollowRepository>();
    private readonly IBlockRepository _blocks = Substitute.For<IBlockRepository>();
    private readonly ICommentRepository _comments = Substitute.For<ICommentRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly FeedAscent _ascent = Ascent(FeedVisibility.Public);

    public CommentHandlerTests()
    {
        _clock.UtcNow.Returns(Now);
        _feedAscents.GetAsync(_ascent.Id, Arg.Any<CancellationToken>()).Returns(_ascent);
        _profiles.GetByUserIdAsync(Owner, Arg.Any<CancellationToken>())
            .Returns(SocialProfile.Project(Owner, ProfileVisibility.Public, Now));
    }

    [Fact]
    public async Task Add_OnAVisibleAscent_StoresItAndReturnsItEditableByItsAuthor()
    {
        Result<CommentResponse> result = await AddHandler().Handle(
            new AddCommentCommand(_ascent.Id, Stranger, "¡Enhorabuena!"), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(new { AuthorId = Stranger, Body = "¡Enhorabuena!", CanEdit = true, CanDelete = true, IsHidden = false });
        _comments.Received(1).Add(Arg.Is<Comment>(comment => comment!.AscentId == _ascent.Id));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Add_OnYourOwnAscent_IsAllowed()
    {
        Result<CommentResponse> result = await AddHandler().Handle(
            new AddCommentCommand(_ascent.Id, Owner, "Gracias"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Add_AfterTenInTheLastMinute_ReturnsRateLimitedWithoutStoring()
    {
        _comments.CountWrittenSinceAsync(Stranger, Now.AddMinutes(-1), Arg.Any<CancellationToken>())
            .Returns(Comment.MaxPerMinute);

        Result<CommentResponse> result = await AddHandler().Handle(
            new AddCommentCommand(_ascent.Id, Stranger, "Uno más"), CancellationToken.None);

        result.Error.Should().Be(CommentErrors.RateLimited);
        _comments.DidNotReceive().Add(Arg.Any<Comment>());
    }

    [Fact]
    public async Task Add_OnAnAscentYouCannotSee_ReturnsAscentNotFound()
    {
        FeedAscent closed = Ascent(FeedVisibility.FollowersOnly);
        _feedAscents.GetAsync(closed.Id, Arg.Any<CancellationToken>()).Returns(closed);

        Result<CommentResponse> result = await AddHandler().Handle(
            new AddCommentCommand(closed.Id, Stranger, "Hola"), CancellationToken.None);

        result.Error.Should().Be(SocialErrors.AscentNotFound);
    }

    [Fact]
    public async Task Add_EmptyText_IsRejectedBeforeLookingAtTheAscent()
    {
        Result<CommentResponse> result = await AddHandler().Handle(
            new AddCommentCommand(_ascent.Id, Stranger, " "), CancellationToken.None);

        result.Error.Should().Be(CommentErrors.BodyEmpty);
        await _feedAscents.DidNotReceive().GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Add_FromADeletedAccount_ReturnsAccountDeleted()
    {
        _deletedUsers.GetByUserIdAsync(Stranger, Arg.Any<CancellationToken>()).Returns(DeletedUser.Project(Stranger, Now));

        Result<CommentResponse> result = await AddHandler().Handle(
            new AddCommentCommand(_ascent.Id, Stranger, "Hola"), CancellationToken.None);

        result.Error.Should().Be(SocialErrors.AccountDeleted);
    }

    [Fact]
    public async Task Edit_YourOwnComment_SavesTheNewText()
    {
        Comment comment = Stored(Stranger);

        Result result = await EditHandler().Handle(new EditCommentCommand(comment.Id, Stranger, "Editado"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        comment.EditedAtUtc.Should().Be(Now);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Edit_SomeoneElsesComment_EvenAsTheAscentOwner_ReturnsNotFound()
    {
        Comment comment = Stored(Stranger);

        Result result = await EditHandler().Handle(new EditCommentCommand(comment.Id, Owner, "Editado"), CancellationToken.None);

        result.Error.Should().Be(CommentErrors.NotFound);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Edit_AHiddenComment_ReturnsHidden()
    {
        Comment comment = Stored(Stranger);
        comment.Hide();

        Result result = await EditHandler().Handle(new EditCommentCommand(comment.Id, Stranger, "Editado"), CancellationToken.None);

        result.Error.Should().Be(CommentErrors.Hidden);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Delete_ByTheAuthorOrTheAscentOwner_RemovesIt(bool byOwner)
    {
        Comment comment = Stored(Stranger);

        Result result = await DeleteHandler().Handle(
            new DeleteCommentCommand(comment.Id, byOwner ? Owner : Stranger), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _comments.Received(1).Remove(comment);
    }

    [Fact]
    public async Task Delete_BySomeoneElse_ReturnsNotFound()
    {
        Comment comment = Stored(Stranger);

        Result result = await DeleteHandler().Handle(
            new DeleteCommentCommand(comment.Id, Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Should().Be(CommentErrors.NotFound);
        _comments.DidNotReceive().Remove(Arg.Any<Comment>());
    }

    [Fact]
    public async Task Delete_AMissingComment_ReturnsNotFound()
    {
        Result result = await DeleteHandler().Handle(
            new DeleteCommentCommand(Guid.CreateVersion7(), Owner), CancellationToken.None);

        result.Error.Should().Be(CommentErrors.NotFound);
    }

    private Comment Stored(Guid author)
    {
        Comment comment = Comment.Write(new CommentDraft(_ascent.Id, author, "Buena vía")).Value;
        _comments.GetAsync(comment.Id, Arg.Any<CancellationToken>()).Returns(comment);

        return comment;
    }

    private readonly INotificationRepository _notifications = Substitute.For<INotificationRepository>();

    private FeedAscentAccess Access() => new(_feedAscents, _profiles, _follows, _blocks);

    private AddCommentCommandHandler AddHandler() =>
        new(new ActiveAccountGuard(_deletedUsers), Access(), _comments, new Notifier(_notifications), _unitOfWork, _clock);

    private EditCommentCommandHandler EditHandler() =>
        new(new ActiveAccountGuard(_deletedUsers), Access(), _comments, _unitOfWork, _clock);

    private DeleteCommentCommandHandler DeleteHandler() => new(_comments, _feedAscents, _unitOfWork);

    private static FeedAscent Ascent(FeedVisibility visibility) =>
        FeedAscent.FromRegistration(new FeedAscentRegistration(
            new FeedAscentChange(Guid.CreateVersion7(), Owner, Guid.CreateVersion7(), new DateOnly(2026, 7, 1), visibility, Now),
            new FeedPeak(Guid.CreateVersion7(), "Aneto", 3404),
            Now));
}
