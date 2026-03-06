using EwnTodoApi.Services;
using FluentAssertions;

namespace EwnTodoApi.Tests;

public class TodoServiceTests
{
    private readonly TodoService _sut;
    private readonly Guid _defaultListId;

    public TodoServiceTests()
    {
        _sut = new TodoService();
        // The service seeds a default "My Todos" list
        _defaultListId = _sut.GetLists().First().Id;
    }

    // ── Default state ────────────────────────────────────────────

    [Fact]
    public void DefaultListExistsOnInitialization()
    {
        var lists = _sut.GetLists();

        lists.Should().ContainSingle();
        lists.First().Name.Should().Be("My Todos");
    }

    // ── List operations ──────────────────────────────────────────

    [Fact]
    public void CreateList_ReturnsListWithCorrectName()
    {
        var list = _sut.CreateList("Shopping");

        list.Name.Should().Be("Shopping");
        list.Id.Should().NotBeEmpty();
        list.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
    }

    [Fact]
    public void GetLists_ReturnsAllLists()
    {
        _sut.CreateList("Work");
        _sut.CreateList("Personal");

        var lists = _sut.GetLists();

        lists.Should().HaveCount(3); // default + 2 new
    }

    [Fact]
    public void GetList_ReturnsNullForNonexistentList()
    {
        var result = _sut.GetList(Guid.NewGuid());

        result.Should().BeNull();
    }

    // ── Create todo ──────────────────────────────────────────────

    [Fact]
    public void CreateTodo_ReturnsCorrectProperties()
    {
        var todo = _sut.CreateTodo(_defaultListId, "Buy milk");

        todo.Should().NotBeNull();
        todo!.Title.Should().Be("Buy milk");
        todo.TodoListId.Should().Be(_defaultListId);
        todo.IsCompleted.Should().BeFalse();
        todo.Id.Should().NotBeEmpty();
        todo.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
        todo.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public void CreateTodo_TrimsWhitespace()
    {
        var todo = _sut.CreateTodo(_defaultListId, "  Buy milk  ");

        todo.Should().NotBeNull();
        todo!.Title.Should().Be("Buy milk");
    }

    [Fact]
    public void CreateTodo_ReturnsNullForInvalidListId()
    {
        var result = _sut.CreateTodo(Guid.NewGuid(), "Buy milk");

        result.Should().BeNull();
    }

    // ── Get todos ────────────────────────────────────────────────

    [Fact]
    public void GetTodos_ReturnsAllTodosForList()
    {
        _sut.CreateTodo(_defaultListId, "Task 1");
        _sut.CreateTodo(_defaultListId, "Task 2");
        _sut.CreateTodo(_defaultListId, "Task 3");

        var (items, totalCount) = _sut.GetTodos(_defaultListId);

        items.Should().HaveCount(3);
        totalCount.Should().Be(3);
    }

    [Fact]
    public void GetTodos_FiltersByActiveStatus()
    {
        var todo1 = _sut.CreateTodo(_defaultListId, "Active task");
        var todo2 = _sut.CreateTodo(_defaultListId, "Completed task");
        _sut.UpdateTodo(_defaultListId, todo2!.Id, null, true);

        var (items, totalCount) = _sut.GetTodos(_defaultListId, status: "active");

        items.Should().ContainSingle();
        items.First().Title.Should().Be("Active task");
        totalCount.Should().Be(1);
    }

    [Fact]
    public void GetTodos_FiltersByCompletedStatus()
    {
        var todo1 = _sut.CreateTodo(_defaultListId, "Active task");
        var todo2 = _sut.CreateTodo(_defaultListId, "Completed task");
        _sut.UpdateTodo(_defaultListId, todo2!.Id, null, true);

        var (items, totalCount) = _sut.GetTodos(_defaultListId, status: "completed");

        items.Should().ContainSingle();
        items.First().Title.Should().Be("Completed task");
        totalCount.Should().Be(1);
    }

    // ── Update todo ──────────────────────────────────────────────

    [Fact]
    public void UpdateTodo_UpdatesTitle()
    {
        var todo = _sut.CreateTodo(_defaultListId, "Old title");

        var updated = _sut.UpdateTodo(_defaultListId, todo!.Id, "New title", null);

        updated.Should().NotBeNull();
        updated!.Title.Should().Be("New title");
    }

    [Fact]
    public void UpdateTodo_UpdatesCompletionStatus()
    {
        var todo = _sut.CreateTodo(_defaultListId, "Some task");

        var updated = _sut.UpdateTodo(_defaultListId, todo!.Id, null, true);

        updated.Should().NotBeNull();
        updated!.IsCompleted.Should().BeTrue();
    }

    [Fact]
    public void UpdateTodo_SetsUpdatedAtTimestamp()
    {
        var todo = _sut.CreateTodo(_defaultListId, "Some task");
        todo!.UpdatedAt.Should().BeNull();

        var updated = _sut.UpdateTodo(_defaultListId, todo.Id, "Changed", null);

        updated!.UpdatedAt.Should().NotBeNull();
        updated.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
    }

    [Fact]
    public void UpdateTodo_ReturnsNullForNonexistentTodo()
    {
        var result = _sut.UpdateTodo(_defaultListId, Guid.NewGuid(), "Title", null);

        result.Should().BeNull();
    }

    [Fact]
    public void UpdateTodo_ReturnsNullForWrongListId()
    {
        var todo = _sut.CreateTodo(_defaultListId, "Some task");
        var otherList = _sut.CreateList("Other");

        var result = _sut.UpdateTodo(otherList.Id, todo!.Id, "Title", null);

        result.Should().BeNull();
    }

    // ── Mark all completed ───────────────────────────────────────

    [Fact]
    public void MarkAllCompleted_MarksAllActiveTodos()
    {
        _sut.CreateTodo(_defaultListId, "Task 1");
        _sut.CreateTodo(_defaultListId, "Task 2");
        _sut.CreateTodo(_defaultListId, "Task 3");

        _sut.MarkAllCompleted(_defaultListId);

        var (items, _) = _sut.GetTodos(_defaultListId, status: "completed");
        items.Should().HaveCount(3);
    }

    [Fact]
    public void MarkAllCompleted_ReturnsCountOfUpdatedTodos()
    {
        _sut.CreateTodo(_defaultListId, "Task 1");
        var todo2 = _sut.CreateTodo(_defaultListId, "Task 2");
        _sut.UpdateTodo(_defaultListId, todo2!.Id, null, true); // already completed
        _sut.CreateTodo(_defaultListId, "Task 3");

        var count = _sut.MarkAllCompleted(_defaultListId);

        count.Should().Be(2); // only the 2 active ones
    }

    // ── Delete todo ──────────────────────────────────────────────

    [Fact]
    public void DeleteTodo_RemovesTodo()
    {
        var todo = _sut.CreateTodo(_defaultListId, "To delete");

        var result = _sut.DeleteTodo(_defaultListId, todo!.Id);

        result.Should().BeTrue();
        _sut.GetTodoById(_defaultListId, todo.Id).Should().BeNull();
    }

    [Fact]
    public void DeleteTodo_ReturnsFalseForNonexistentTodo()
    {
        var result = _sut.DeleteTodo(_defaultListId, Guid.NewGuid());

        result.Should().BeFalse();
    }

    // ── Delete completed ─────────────────────────────────────────

    [Fact]
    public void DeleteCompleted_RemovesOnlyCompletedTodos()
    {
        _sut.CreateTodo(_defaultListId, "Active task");
        var todo2 = _sut.CreateTodo(_defaultListId, "Completed task");
        _sut.UpdateTodo(_defaultListId, todo2!.Id, null, true);

        _sut.DeleteCompleted(_defaultListId);

        var (items, totalCount) = _sut.GetTodos(_defaultListId);
        items.Should().ContainSingle();
        items.First().Title.Should().Be("Active task");
        totalCount.Should().Be(1);
    }

    [Fact]
    public void DeleteCompleted_ReturnsCountOfDeletedTodos()
    {
        var todo1 = _sut.CreateTodo(_defaultListId, "Done 1");
        var todo2 = _sut.CreateTodo(_defaultListId, "Done 2");
        _sut.CreateTodo(_defaultListId, "Still active");
        _sut.UpdateTodo(_defaultListId, todo1!.Id, null, true);
        _sut.UpdateTodo(_defaultListId, todo2!.Id, null, true);

        var count = _sut.DeleteCompleted(_defaultListId);

        count.Should().Be(2);
    }

    // ── Paging ───────────────────────────────────────────────────

    [Fact]
    public void GetTodos_PagingReturnsCorrectPageAndTotalCount()
    {
        for (var i = 1; i <= 15; i++)
            _sut.CreateTodo(_defaultListId, $"Task {i}");

        var (page1Items, totalCount) = _sut.GetTodos(_defaultListId, page: 1, pageSize: 5);
        var (page2Items, _) = _sut.GetTodos(_defaultListId, page: 2, pageSize: 5);
        var (page3Items, _) = _sut.GetTodos(_defaultListId, page: 3, pageSize: 5);

        totalCount.Should().Be(15);
        page1Items.Should().HaveCount(5);
        page2Items.Should().HaveCount(5);
        page3Items.Should().HaveCount(5);

        // Pages should contain different items
        page1Items.Select(t => t.Id)
            .Should().NotIntersectWith(page2Items.Select(t => t.Id));
    }

    // ── Sorting ──────────────────────────────────────────────────

    [Fact]
    public void GetTodos_SortsByTitleAscending()
    {
        _sut.CreateTodo(_defaultListId, "Charlie");
        _sut.CreateTodo(_defaultListId, "Alpha");
        _sut.CreateTodo(_defaultListId, "Bravo");

        var (items, _) = _sut.GetTodos(_defaultListId, sortBy: "title", sortDirection: "asc");

        items.Select(t => t.Title).Should().BeInAscendingOrder();
    }

    [Fact]
    public void GetTodos_SortsByTitleDescending()
    {
        _sut.CreateTodo(_defaultListId, "Charlie");
        _sut.CreateTodo(_defaultListId, "Alpha");
        _sut.CreateTodo(_defaultListId, "Bravo");

        var (items, _) = _sut.GetTodos(_defaultListId, sortBy: "title", sortDirection: "desc");

        items.Select(t => t.Title).Should().BeInDescendingOrder();
    }

    [Fact]
    public void GetTodos_DefaultSortIsCreatedAtAscending()
    {
        _sut.CreateTodo(_defaultListId, "First");
        _sut.CreateTodo(_defaultListId, "Second");
        _sut.CreateTodo(_defaultListId, "Third");

        var (items, _) = _sut.GetTodos(_defaultListId);

        items.Select(t => t.CreatedAt).Should().BeInAscendingOrder();
    }
}
