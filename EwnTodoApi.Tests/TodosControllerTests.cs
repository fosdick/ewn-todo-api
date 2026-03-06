using EwnTodoApi.Controllers;
using EwnTodoApi.DTOs;
using EwnTodoApi.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace EwnTodoApi.Tests;

public class TodosControllerTests
{
    private readonly TodoService _service;
    private readonly TodosController _sut;
    private readonly Guid _defaultListId;

    public TodosControllerTests()
    {
        _service = new TodoService();
        _sut = new TodosController(_service);
        _defaultListId = _service.GetLists().First().Id;
    }

    // ── POST — Create ────────────────────────────────────────────

    [Fact]
    public void Create_Returns201WithCreatedTodo()
    {
        var request = new CreateTodoRequest { Title = "Buy milk" };

        var result = _sut.Create(_defaultListId, request);

        var created = result.Should().BeOfType<CreatedAtActionResult>().Subject;
        created.StatusCode.Should().Be(201);
        var response = created.Value.Should().BeOfType<TodoResponse>().Subject;
        response.Title.Should().Be("Buy milk");
        response.IsCompleted.Should().BeFalse();
        response.TodoListId.Should().Be(_defaultListId);
    }

    [Fact]
    public void Create_Returns404ForNonexistentList()
    {
        var request = new CreateTodoRequest { Title = "Buy milk" };

        var result = _sut.Create(Guid.NewGuid(), request);

        result.Should().BeOfType<NotFoundObjectResult>()
            .Which.StatusCode.Should().Be(404);
    }

    // Note: 400 for missing title and title exceeding 255 chars are handled
    // automatically by [ApiController] model validation before the action is
    // invoked, so they can't be tested by calling the method directly.
    // Those would require WebApplicationFactory integration tests.

    // ── GET — Get all ────────────────────────────────────────────

    [Fact]
    public void GetAll_ReturnsPagedResults()
    {
        _service.CreateTodo(_defaultListId, "Task 1");
        _service.CreateTodo(_defaultListId, "Task 2");
        _service.CreateTodo(_defaultListId, "Task 3");

        var result = _sut.GetAll(_defaultListId);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<PagedResponse<TodoResponse>>().Subject;
        response.Items.Should().HaveCount(3);
        response.TotalCount.Should().Be(3);
        response.Page.Should().Be(1);
        response.PageSize.Should().Be(10);
        response.TotalPages.Should().Be(1);
    }

    [Fact]
    public void GetAll_FiltersbyStatusCorrectly()
    {
        var todo1 = _service.CreateTodo(_defaultListId, "Active");
        var todo2 = _service.CreateTodo(_defaultListId, "Done");
        _service.UpdateTodo(_defaultListId, todo2!.Id, null, true);

        var result = _sut.GetAll(_defaultListId, status: "completed");

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<PagedResponse<TodoResponse>>().Subject;
        response.Items.Should().ContainSingle();
        response.Items.First().Title.Should().Be("Done");
    }

    [Fact]
    public void GetAll_Returns404ForNonexistentList()
    {
        var result = _sut.GetAll(Guid.NewGuid());

        result.Should().BeOfType<NotFoundObjectResult>()
            .Which.StatusCode.Should().Be(404);
    }

    [Fact]
    public void GetAll_Returns400ForInvalidPage()
    {
        var result = _sut.GetAll(_defaultListId, page: 0);

        result.Should().BeOfType<BadRequestObjectResult>()
            .Which.StatusCode.Should().Be(400);
    }

    [Fact]
    public void GetAll_Returns400ForInvalidPageSize()
    {
        var result = _sut.GetAll(_defaultListId, pageSize: 101);

        result.Should().BeOfType<BadRequestObjectResult>()
            .Which.StatusCode.Should().Be(400);
    }

    [Fact]
    public void GetAll_Returns400ForInvalidSortBy()
    {
        var result = _sut.GetAll(_defaultListId, sortBy: "invalid");

        result.Should().BeOfType<BadRequestObjectResult>()
            .Which.StatusCode.Should().Be(400);
    }

    // ── PUT — Update ─────────────────────────────────────────────

    [Fact]
    public void Update_Returns200WithUpdatedTodo()
    {
        var todo = _service.CreateTodo(_defaultListId, "Original");
        var request = new UpdateTodoRequest { Title = "Updated", IsCompleted = true };

        var result = _sut.Update(_defaultListId, todo!.Id, request);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<TodoResponse>().Subject;
        response.Title.Should().Be("Updated");
        response.IsCompleted.Should().BeTrue();
    }

    [Fact]
    public void Update_Returns404ForNonexistentTodo()
    {
        var request = new UpdateTodoRequest { Title = "Updated" };

        var result = _sut.Update(_defaultListId, Guid.NewGuid(), request);

        result.Should().BeOfType<NotFoundObjectResult>()
            .Which.StatusCode.Should().Be(404);
    }

    // ── DELETE — Delete ──────────────────────────────────────────

    [Fact]
    public void Delete_Returns204()
    {
        var todo = _service.CreateTodo(_defaultListId, "To delete");

        var result = _sut.Delete(_defaultListId, todo!.Id);

        result.Should().BeOfType<NoContentResult>()
            .Which.StatusCode.Should().Be(204);
    }

    [Fact]
    public void Delete_Returns404ForNonexistentTodo()
    {
        var result = _sut.Delete(_defaultListId, Guid.NewGuid());

        result.Should().BeOfType<NotFoundObjectResult>()
            .Which.StatusCode.Should().Be(404);
    }

    // ── PUT — Mark all completed ─────────────────────────────────

    [Fact]
    public void MarkAllCompleted_ReturnsCount()
    {
        _service.CreateTodo(_defaultListId, "Task 1");
        _service.CreateTodo(_defaultListId, "Task 2");

        var result = _sut.MarkAllCompleted(_defaultListId);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        // Anonymous type — check via dynamic or string
        ok.Value.Should().NotBeNull();
        ok.Value!.ToString().Should().Contain("2");
    }

    [Fact]
    public void MarkAllCompleted_Returns404ForNonexistentList()
    {
        var result = _sut.MarkAllCompleted(Guid.NewGuid());

        result.Should().BeOfType<NotFoundObjectResult>()
            .Which.StatusCode.Should().Be(404);
    }

    // ── DELETE — Delete completed ────────────────────────────────

    [Fact]
    public void DeleteCompleted_ReturnsCount()
    {
        var todo1 = _service.CreateTodo(_defaultListId, "Done 1");
        var todo2 = _service.CreateTodo(_defaultListId, "Done 2");
        _service.CreateTodo(_defaultListId, "Active");
        _service.UpdateTodo(_defaultListId, todo1!.Id, null, true);
        _service.UpdateTodo(_defaultListId, todo2!.Id, null, true);

        var result = _sut.DeleteCompleted(_defaultListId);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().NotBeNull();
        ok.Value!.ToString().Should().Contain("2");
    }

    [Fact]
    public void DeleteCompleted_Returns404ForNonexistentList()
    {
        var result = _sut.DeleteCompleted(Guid.NewGuid());

        result.Should().BeOfType<NotFoundObjectResult>()
            .Which.StatusCode.Should().Be(404);
    }
}
