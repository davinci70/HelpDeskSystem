using FluentAssertions;
using HelpDesk.Domain.Entities.Tickets;
using HelpDesk.Domain.Entities.Tickets.Events.TicketCommentEvents;
using HelpDesk.Domain.Entities.Tickets.Events.TicketEvents;
using HelpDesk.Domain.Enums;

namespace HelpDesk.Domain.Tests.Entities;

public class TicketTests
{
    private const int CategoryId = 1;
    private const int CreatedByUserId = 10;
    private const int AgentId = 20;
    private const int ActionByUserId = 30;

    private static Ticket CreateTicket(TicketPriority priority = TicketPriority.Medium)
    {
        return Ticket.Create("Sample Title", "Sample Description", CategoryId, priority, CreatedByUserId);
    }

    private static Ticket CreateClosedTicket()
    {
        var ticket = CreateTicket();

        ticket.Assign(AgentId, ActionByUserId);
        ticket.StartProgress(ActionByUserId);
        ticket.Resolve(ActionByUserId);
        ticket.Close(ActionByUserId);
        ticket.ClearDomainEvents();

        return ticket;
    }

    [Fact]
    public void Create_ShouldCreateTicketWithExpectedValues()
    {
        // Act
        var ticket = CreateTicket();

        // Assert
        ticket.Title.Should().Be("Sample Title");
        ticket.Description.Should().Be("Sample Description");
        ticket.CategoryId.Should().Be(CategoryId);
        ticket.Priority.Should().Be(TicketPriority.Medium);
        ticket.CreatedByUserId.Should().Be(CreatedByUserId);
        ticket.Status.Should().Be(TicketStatus.Open);
        ticket.AssigneeId.Should().BeNull();
        ticket.CreatedAtUtc.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Create_ShouldRaiseTicketCreatedDomainEvent()
    {
        // Act
        var ticket = CreateTicket();

        // Assert
        ticket.DomainEvents.Should().ContainSingle();

        var domainEvent = ticket.DomainEvents.Single();

        domainEvent.Should().BeOfType<TicketCreatedDomainEvent>();

        var createdEvent = (TicketCreatedDomainEvent)domainEvent;

        createdEvent.Ticket.Should().BeSameAs(ticket);
        createdEvent.OccurredOn.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void Create_ShouldThrow_WhenTitleIsEmpty(string title)
    {
        // Act
        var act = () => Ticket.Create(
            title,
            "Valid description",
            CategoryId,
            TicketPriority.Medium,
            CreatedByUserId);

        // Assert
        act.Should()
            .Throw<ArgumentException>()
            .WithParameterName("title");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void Create_ShouldThrow_WhenDescriptionIsEmpty(string description)
    {
        // Act
        var act = () => Ticket.Create(
            "Valid title",
            description,
            CategoryId,
            TicketPriority.Medium,
            CreatedByUserId);

        // Assert
        act.Should()
            .Throw<ArgumentException>()
            .WithParameterName("description");
    }

    [Fact]
    public void Create_ShouldThrow_WhenCategoryIdIsInvalid()
    {
        // Act
        var act = () => Ticket.Create(
            "Valid title",
            "Valid description",
            0,
            TicketPriority.Medium,
            CreatedByUserId);

        // Assert
        act.Should()
            .Throw<ArgumentException>()
            .WithParameterName("categoryId");
    }

    [Fact]
    public void Create_ShouldThrow_WhenCreatedByUserIdIsInvalid()
    {
        // Act
        var act = () => Ticket.Create(
            "Valid title",
            "Valid description",
            CategoryId,
            TicketPriority.Medium,
            0);

        // Assert
        act.Should()
            .Throw<ArgumentException>()
            .WithParameterName("createdByUserId");
    }

    [Fact]
    public void Create_ShouldTrimTitleAndDescription()
    {
        // Act
        var ticket = Ticket.Create(
            "  Test ticket  ",
            "  Test description  ",
            CategoryId,
            TicketPriority.High,
            CreatedByUserId);

        // Assert
        ticket.Title.Should().Be("Test ticket");
        ticket.Description.Should().Be("Test description");
    }

    [Fact]
    public void Assign_ShouldSetAssigneeAndRaiseDomainEvent()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.ClearDomainEvents();

        // Act
        ticket.Assign(AgentId, ActionByUserId);

        // Assert
        ticket.AssigneeId.Should().Be(AgentId);
        ticket.DomainEvents.Should().ContainSingle();

        var domainEvent = ticket.DomainEvents.Single()
            .Should()
            .BeOfType<TicketAssignedDomainEvent>()
            .Subject;

        domainEvent.TicketId.Should().Be(ticket.Id);
        domainEvent.UserId.Should().Be(AgentId);
        domainEvent.ActionByUserId.Should().Be(ActionByUserId);
    }

    [Fact]
    public void Assign_ShouldThrow_WhenUserIdIsInvalid()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.ClearDomainEvents();

        // Act
        var act = () => ticket.Assign(0, ActionByUserId);

        // Assert
        act.Should()
            .Throw<ArgumentException>()
            .WithParameterName("userId");
    }

    [Fact]
    public void Assign_ShouldThrow_WhenAssignedByUserIdIsInvalid()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.ClearDomainEvents();

        // Act
        var act = () => ticket.Assign(AgentId, 0);

        // Assert
        act.Should()
            .Throw<ArgumentException>()
            .WithParameterName("actionByUserId");
    }

    [Fact]
    public void StartProgress_ShouldReturnNotAssigned_WhenTicketHasNoAssignee()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.ClearDomainEvents();

        // Act
        var result = ticket.StartProgress(ActionByUserId);

        // Assert
        result.Should().Be(TicketTransitionResult.NotAssigned);
        ticket.Status.Should().Be(TicketStatus.Open);
        ticket.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void StartProgress_ShouldReturnInvalidStatus_WhenTicketIsNotOpen()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.Assign(AgentId, ActionByUserId);
        ticket.StartProgress(ActionByUserId);
        ticket.ClearDomainEvents();

        // Act
        var result = ticket.StartProgress(ActionByUserId);

        // Assert
        result.Should().Be(TicketTransitionResult.InvalidStatus);
        ticket.Status.Should().Be(TicketStatus.InProgress);
        ticket.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void StartProgress_ShouldChangeStatusAndRaiseDomainEvent()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.Assign(AgentId, ActionByUserId);
        ticket.ClearDomainEvents();

        // Act
        var result = ticket.StartProgress(ActionByUserId);

        // Assert
        result.Should().Be(TicketTransitionResult.Success);
        ticket.Status.Should().Be(TicketStatus.InProgress);
        ticket.DomainEvents.Should().ContainSingle();

        var domainEvent = ticket.DomainEvents.Single()
            .Should()
            .BeOfType<TicketStartedDomainEvent>()
            .Subject;

        domainEvent.TicketId.Should().Be(ticket.Id);
    }

    [Fact]
    public void Resolve_ShouldReturnInvalidStatus_WhenTicketIsNotInProgress()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.ClearDomainEvents();

        // Act
        var result = ticket.Resolve(ActionByUserId);

        // Assert
        result.Should().Be(TicketTransitionResult.InvalidStatus);
        ticket.Status.Should().Be(TicketStatus.Open);
        ticket.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Resolve_ShouldThrow_WhenResolvedByUserIdIsInvalid()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.Assign(AgentId, ActionByUserId);
        ticket.StartProgress(ActionByUserId);
        ticket.ClearDomainEvents();

        // Act
        var act = () => ticket.Resolve(0);

        // Assert
        act.Should()
            .Throw<ArgumentException>()
            .WithParameterName("actionByUserId");

        ticket.Status.Should().Be(TicketStatus.InProgress);
        ticket.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Resolve_ShouldChangeStatusAndRaiseDomainEvent()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.Assign(AgentId, ActionByUserId);
        ticket.StartProgress(ActionByUserId);
        ticket.ClearDomainEvents();

        // Act
        var result = ticket.Resolve(ActionByUserId);

        // Assert
        result.Should().Be(TicketTransitionResult.Success);
        ticket.Status.Should().Be(TicketStatus.Resolved);
        ticket.DomainEvents.Should().ContainSingle();
        ticket.DomainEvents.Single().Should().BeOfType<TicketResolvedDomainEvent>();
    }

    [Fact]
    public void Close_ShouldReturnInvalidStatus_WhenTicketIsNotResolved()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.ClearDomainEvents();

        // Act
        var result = ticket.Close(ActionByUserId);

        // Assert
        result.Should().Be(TicketTransitionResult.InvalidStatus);
        ticket.Status.Should().Be(TicketStatus.Open);
        ticket.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Close_ShouldChangeStatusAndRaiseDomainEvent()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.Assign(AgentId, ActionByUserId);
        ticket.StartProgress(ActionByUserId);
        ticket.Resolve(ActionByUserId);
        ticket.ClearDomainEvents();

        // Act
        var result = ticket.Close(ActionByUserId);

        // Assert
        result.Should().Be(TicketTransitionResult.Success);
        ticket.Status.Should().Be(TicketStatus.Closed);
        ticket.DomainEvents.Should().ContainSingle();
        ticket.DomainEvents.Single().Should().BeOfType<TicketClosedDomainEvent>();
    }

    [Fact]
    public void Reopen_ShouldReturnInvalidStatus_WhenTicketIsNotClosed()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.ClearDomainEvents();

        // Act
        var result = ticket.Reopen(ActionByUserId);

        // Assert
        result.Should().Be(TicketTransitionResult.InvalidStatus);
        ticket.Status.Should().Be(TicketStatus.Open);
        ticket.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Reopen_ShouldChangeStatusAndRaiseDomainEvent()
    {
        // Arrange
        var ticket = CreateClosedTicket();

        // Act
        var result = ticket.Reopen(ActionByUserId);

        // Assert
        result.Should().Be(TicketTransitionResult.Success);
        ticket.Status.Should().Be(TicketStatus.Open);
        ticket.DomainEvents.Should().ContainSingle();
        ticket.DomainEvents.Single().Should().BeOfType<TicketReopenedDomainEvent>();
    }

    [Fact]
    public void AddComment_ShouldAddCommentToTicket()
    {
        // Arrange
        var ticket = CreateTicket();
        const string content = "This is a test comment.";

        // Act
        var comment = ticket.AddComment(content, CreatedByUserId, isInternal: false);

        // Assert
        comment.Should().NotBeNull();
        comment.Content.Should().Be(content);
        comment.CreatedByUserId.Should().Be(CreatedByUserId);
        comment.IsInternal.Should().BeFalse();

        ticket.Comments.Should().ContainSingle();
        ticket.Comments.Single().Should().BeSameAs(comment);
    }

    [Fact]
    public void AddComment_ShouldRaiseCommentAddedDomainEvent()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.ClearDomainEvents();

        // Act
        var comment = ticket.AddComment("A comment", CreatedByUserId, isInternal: true);

        // Assert
        ticket.DomainEvents.Should().ContainSingle();

        var domainEvent = ticket.DomainEvents.Single()
            .Should()
            .BeOfType<TicketCommentAddedDomainEvent>()
            .Subject;

        domainEvent.Comment.Should().BeSameAs(comment);
        domainEvent.ActionByUserId.Should().Be(CreatedByUserId);
    }

    [Fact]
    public void AddComment_ShouldThrow_WhenTicketIsClosed()
    {
        // Arrange
        var ticket = CreateClosedTicket();

        // Act
        var act = () => ticket.AddComment("Too late", CreatedByUserId, isInternal: false);

        // Assert
        act.Should()
            .Throw<InvalidOperationException>()
            .WithMessage("Cannot add a comment to a closed ticket.");

        ticket.Comments.Should().BeEmpty();
    }

    [Fact]
    public void UpdateComment_ShouldThrow_WhenTicketIsClosed()
    {
        // Arrange
        var ticket = CreateTicket();
        var comment = ticket.AddComment("Original", CreatedByUserId, isInternal: false);

        ticket.Assign(AgentId, ActionByUserId);
        ticket.StartProgress(ActionByUserId);
        ticket.Resolve(ActionByUserId);
        ticket.Close(ActionByUserId);

        // Act
        var act = () => ticket.UpdateComment(comment, "Changed", ActionByUserId);

        // Assert
        act.Should()
            .Throw<InvalidOperationException>()
            .WithMessage("Cannot update a comment on a closed ticket.");

        comment.Content.Should().Be("Original");
    }

    [Fact]
    public void DeleteComment_ShouldThrow_WhenTicketIsClosed()
    {
        // Arrange
        var ticket = CreateTicket();
        var comment = ticket.AddComment("Original", CreatedByUserId, isInternal: false);

        ticket.Assign(AgentId, ActionByUserId);
        ticket.StartProgress(ActionByUserId);
        ticket.Resolve(ActionByUserId);
        ticket.Close(ActionByUserId);

        // Act
        var act = () => ticket.DeleteComment(comment, ActionByUserId);

        // Assert
        act.Should()
            .Throw<InvalidOperationException>()
            .WithMessage("Cannot delete a comment on a closed ticket.");

        comment.DeletedAtUtc.Should().BeNull();
    }

    [Fact]
    public void ClearDomainEvents_ShouldRemoveAllEvents()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.DomainEvents.Should().ContainSingle();

        // Act
        ticket.ClearDomainEvents();

        // Assert
        ticket.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void AddComment_ShouldTrimContent()
    {
        // Arrange
        var ticket = CreateTicket();

        // Act
        var comment = ticket.AddComment("  Test comment  ", CreatedByUserId, isInternal: false);

        // Assert
        comment.Content.Should().Be("Test comment");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void AddComment_ShouldThrow_WhenContentIsEmpty(string content)
    {
        // Arrange
        var ticket = CreateTicket();

        // Act
        var act = () => ticket.AddComment(content, CreatedByUserId, isInternal: false);

        // Assert
        act.Should()
            .Throw<ArgumentException>()
            .WithParameterName(nameof(content));

        ticket.Comments.Should().BeEmpty();
    }

    [Fact]
    public void Comments_ShouldExposeReadOnlyCollection()
    {
        // Arrange
        var ticket = CreateTicket();

        ticket.AddComment("First comment", CreatedByUserId, isInternal: false);
        ticket.AddComment("Second comment", CreatedByUserId, isInternal: false);

        // Act
        var comments = ticket.Comments;

        // Assert
        comments.Should().HaveCount(2);
    }

    [Fact]
    public void Update_ShouldChangeTheDetailsAndRaiseDetailsUpdatedEvent()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.ClearDomainEvents();

        // Act
        ticket.Update("New title", "New description", TicketPriority.Medium, CategoryId, ActionByUserId);

        // Assert
        ticket.Title.Should().Be("New title");
        ticket.Description.Should().Be("New description");
        ticket.DomainEvents.Should().ContainSingle();
        ticket.DomainEvents.Single().Should().BeOfType<TicketDetailsUpdatedDomainEvent>();
    }

    [Fact]
    public void Update_ShouldRaisePriorityChangedEvent_WhenThePriorityChanges()
    {
        // Arrange
        var ticket = CreateTicket(TicketPriority.Low);
        ticket.ClearDomainEvents();

        // Act
        ticket.Update("Sample Title", "Sample Description", TicketPriority.High, CategoryId, ActionByUserId);

        // Assert
        ticket.Priority.Should().Be(TicketPriority.High);
        ticket.DomainEvents.Should().ContainSingle();

        var domainEvent = ticket.DomainEvents.Single()
            .Should()
            .BeOfType<TicketPriorityChangedDomainEvent>()
            .Subject;

        domainEvent.PreviousPriority.Should().Be(TicketPriority.Low);
        domainEvent.CurrentPriority.Should().Be(TicketPriority.High);
        domainEvent.ActionByUserId.Should().Be(ActionByUserId);
    }

    [Fact]
    public void Update_ShouldRaiseCategoryChangedEvent_WhenTheCategoryChanges()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.ClearDomainEvents();

        // Act
        ticket.Update("Sample Title", "Sample Description", TicketPriority.Medium, 7, ActionByUserId);

        // Assert
        ticket.CategoryId.Should().Be(7);
        ticket.DomainEvents.Should().ContainSingle();

        var domainEvent = ticket.DomainEvents.Single()
            .Should()
            .BeOfType<TicketCategoryChangedDomainEvent>()
            .Subject;

        domainEvent.PreviousCategoryId.Should().Be(CategoryId);
        domainEvent.CurrentCategoryId.Should().Be(7);
    }

    [Fact]
    public void Update_ShouldNotRaiseAnyEvent_WhenNothingChanged()
    {
        // Arrange
        var ticket = CreateTicket();
        ticket.ClearDomainEvents();

        // Act
        ticket.Update("Sample Title", "Sample Description", TicketPriority.Medium, CategoryId, ActionByUserId);

        // Assert
        ticket.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Update_ShouldThrow_WhenTitleIsEmpty()
    {
        // Arrange
        var ticket = CreateTicket();

        // Act
        var act = () => ticket.Update("  ", "Sample Description", TicketPriority.Medium, CategoryId, ActionByUserId);

        // Assert
        act.Should()
            .Throw<ArgumentException>()
            .WithParameterName("title");

        ticket.Title.Should().Be("Sample Title");
    }

    [Fact]
    public void Update_ShouldThrow_WhenCategoryIdIsInvalid()
    {
        // Arrange
        var ticket = CreateTicket();

        // Act
        var act = () => ticket.Update("Sample Title", "Sample Description", TicketPriority.Medium, 0, ActionByUserId);

        // Assert
        act.Should()
            .Throw<ArgumentException>()
            .WithParameterName("categoryId");
    }
}
