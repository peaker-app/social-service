using Common.Domain.Results;
using FluentAssertions;
using SocialService.Domain.Comments;
using Xunit;

namespace SocialService.Domain.UnitTests.Comments;

public sealed class CommentTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid AscentId = Guid.CreateVersion7();
    private static readonly Guid Author = Guid.CreateVersion7();
    private static readonly Guid AscentOwner = Guid.CreateVersion7();

    [Fact]
    public void Write_WithText_KeepsItTrimmedAndVisible()
    {
        Result<Comment> comment = Comment.Write(new CommentDraft(AscentId, Author, "  ¡Buena cima!  "));

        comment.Value.Should().BeEquivalentTo(new
        {
            AscentId,
            AuthorId = Author,
            Body = "¡Buena cima!",
            EditedAtUtc = (DateTime?)null,
            ModerationStatus = CommentModerationStatus.Visible
        });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Write_WithoutText_ReturnsBodyEmpty(string? body)
    {
        Comment.Write(new CommentDraft(AscentId, Author, body)).Error.Should().Be(CommentErrors.BodyEmpty);
    }

    [Fact]
    public void Write_AtTheLimit_IsAcceptedButOneMoreIsNot()
    {
        Comment.Write(new CommentDraft(AscentId, Author, new string('a', Comment.MaxBodyLength))).IsSuccess
            .Should().BeTrue();
        Comment.Write(new CommentDraft(AscentId, Author, new string('a', Comment.MaxBodyLength + 1))).Error
            .Should().Be(CommentErrors.BodyTooLong);
    }

    [Fact]
    public void Write_ScriptTag_IsStoredAsPlainText()
    {
        Comment.Write(new CommentDraft(AscentId, Author, "<script>alert(1)</script>")).Value.Body
            .Should().Be("<script>alert(1)</script>");
    }

    [Fact]
    public void Edit_ByItsAuthor_ReplacesTheTextAndMarksItEdited()
    {
        Comment comment = Written();

        Result result = comment.Edit("Corregido", Author, Now);

        result.IsSuccess.Should().BeTrue();
        comment.Body.Should().Be("Corregido");
        comment.EditedAtUtc.Should().Be(Now);
    }

    [Fact]
    public void Edit_BySomeoneElse_ReturnsNotFoundAndKeepsTheText()
    {
        Comment comment = Written();

        comment.Edit("Otro texto", AscentOwner, Now).Error.Should().Be(CommentErrors.NotFound);
        comment.Body.Should().Be("Buena vía");
    }

    [Fact]
    public void Edit_WhenHidden_ReturnsHidden()
    {
        Comment comment = Written();
        comment.Hide();

        comment.Edit("Otro texto", Author, Now).Error.Should().Be(CommentErrors.Hidden);
    }

    [Fact]
    public void Edit_WithEmptyText_ReturnsBodyEmptyAndIsNotMarkedEdited()
    {
        Comment comment = Written();

        comment.Edit(" ", Author, Now).Error.Should().Be(CommentErrors.BodyEmpty);
        comment.EditedAtUtc.Should().BeNull();
    }

    [Fact]
    public void CanBeDeletedBy_AuthorOrAscentOwnerOnly()
    {
        Comment comment = Written();

        comment.CanBeDeletedBy(Author, AscentOwner).Should().BeTrue();
        comment.CanBeDeletedBy(AscentOwner, AscentOwner).Should().BeTrue();
        comment.CanBeDeletedBy(Guid.CreateVersion7(), AscentOwner).Should().BeFalse();
        comment.CanBeDeletedBy(null, AscentOwner).Should().BeFalse();
    }

    [Fact]
    public void CanBeEditedBy_OnlyTheAuthorAndNeverWhileHidden()
    {
        Comment comment = Written();

        comment.CanBeEditedBy(Author).Should().BeTrue();
        comment.CanBeEditedBy(AscentOwner).Should().BeFalse();
        comment.Hide();
        comment.CanBeEditedBy(Author).Should().BeFalse();
    }

    [Fact]
    public void Hidden_IsVisibleOnlyToItsAuthorUntilRestored()
    {
        Comment comment = Written();
        comment.Hide();

        comment.IsVisibleTo(Author).Should().BeTrue();
        comment.IsVisibleTo(AscentOwner).Should().BeFalse();
        comment.IsVisibleTo(null).Should().BeFalse();

        comment.Restore();

        comment.IsVisibleTo(null).Should().BeTrue();
    }

    private static Comment Written() => Comment.Write(new CommentDraft(AscentId, Author, "Buena vía")).Value;
}
