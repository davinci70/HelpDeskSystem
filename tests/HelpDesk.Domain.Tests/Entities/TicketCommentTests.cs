using FluentAssertions;
using HelpDesk.Domain.Entities.Tickets;

namespace HelpDesk.Domain.Tests.Entities;

public sealed class TicketCommentTests
{
    private const int CreatedByUserId = 10;

    private static TicketComment CreateComment(string content = "This is a comment.")
    {
        return TicketComment.Create(content, CreatedByUserId, isInternal: false);
    }

    [Fact]
    public void Create_ShouldCreateComment_WithValidContent()
    {
        // Act
        var comment = CreateComment();

        // Assert
        comment.Content.Should().Be("This is a comment.");
        comment.CreatedByUserId.Should().Be(CreatedByUserId);
        comment.IsInternal.Should().BeFalse();
        comment.CreatedAtUtc.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Create_ShouldKeepTheInternalFlag()
    {
        // Act
        var comment = TicketComment.Create("Internal note.", CreatedByUserId, isInternal: true);

        // Assert
        comment.IsInternal.Should().BeTrue();
    }

    [Fact]
    public void Create_ShouldThrow_WhenUserIdIsInvalid()
    {
        // Act
        var act = () => TicketComment.Create("A comment.", 0, isInternal: false);

        // Assert
        act.Should()
            .Throw<ArgumentException>()
            .WithParameterName("createdByUserId");
    }

    [Fact]
    public void Create_ShouldTrimContent()
    {
        // Act
        var comment = CreateComment("  This is a comment.  ");

        // Assert
        comment.Content.Should().Be("This is a comment.");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void Create_ShouldThrow_WhenContentIsEmpty(string content)
    {
        // Act
        var act = () => TicketComment.Create(content, CreatedByUserId, isInternal: false);

        // Assert
        act.Should()
            .Throw<ArgumentException>()
            .WithParameterName("content");
    }

    [Fact]
    public void UpdateContent_ShouldUpdateContentAndStampUpdatedAt()
    {
        // Arrange
        var comment = CreateComment("Original content.");

        // Act
        comment.UpdateContent("Updated content.");

        // Assert
        comment.Content.Should().Be("Updated content.");
        comment.UpdatedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public void UpdateContent_ShouldTrimContent()
    {
        // Arrange
        var comment = CreateComment("Original content.");

        // Act
        comment.UpdateContent("  Updated content.  ");

        // Assert
        comment.Content.Should().Be("Updated content.");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void UpdateContent_ShouldThrow_WhenContentIsEmpty(string content)
    {
        // Arrange
        var comment = CreateComment("Original content.");

        // Act
        var act = () => comment.UpdateContent(content);

        // Assert
        act.Should()
            .Throw<ArgumentException>()
            .WithParameterName("content");

        comment.Content.Should().Be("Original content.");
    }

    [Fact]
    public void UpdateContent_ShouldThrow_WhenCommentIsDeleted()
    {
        // Arrange
        var comment = CreateComment("Original content.");
        comment.Delete(CreatedByUserId);

        // Act
        var act = () => comment.UpdateContent("Updated content.");

        // Assert
        act.Should()
            .Throw<InvalidOperationException>()
            .WithMessage("Cannot update a deleted comment.");
    }

    [Fact]
    public void Delete_ShouldMarkTheCommentAsDeleted()
    {
        // Arrange
        var comment = CreateComment();

        // Act
        comment.Delete(CreatedByUserId);

        // Assert
        comment.DeletedAtUtc.Should().NotBeNull();
        comment.DeletedByUserId.Should().Be(CreatedByUserId);
    }

    [Fact]
    public void Delete_ShouldThrow_WhenAlreadyDeleted()
    {
        // Arrange
        var comment = CreateComment();
        comment.Delete(CreatedByUserId);

        // Act
        var act = () => comment.Delete(CreatedByUserId);

        // Assert
        act.Should()
            .Throw<InvalidOperationException>()
            .WithMessage("Comment is already deleted.");
    }

    [Fact]
    public void Delete_ShouldThrow_WhenUserIdIsInvalid()
    {
        // Arrange
        var comment = CreateComment();

        // Act
        var act = () => comment.Delete(0);

        // Assert
        act.Should()
            .Throw<ArgumentException>()
            .WithParameterName("deletedByUserId");
    }
}
