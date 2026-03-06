using Asp.Versioning;
using EwnTodoApi.DTOs;
using EwnTodoApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace EwnTodoApi.Controllers;

/// <summary>
/// Manages todos within a specific todo list.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/lists/{listId}/todos")]
public class TodosController : ControllerBase
{
    private readonly ITodoService _todoService;

    private static readonly HashSet<string> ValidSortByValues = new(StringComparer.OrdinalIgnoreCase)
    {
        "createdAt", "title", "updatedAt"
    };

    private static readonly HashSet<string> ValidSortDirectionValues = new(StringComparer.OrdinalIgnoreCase)
    {
        "asc", "desc"
    };

    public TodosController(ITodoService todoService)
    {
        _todoService = todoService;
    }

    /// <summary>
    /// Creates a new todo in the specified list.
    /// </summary>
    /// <param name="listId">The ID of the todo list.</param>
    /// <param name="request">The todo creation request containing the title.</param>
    /// <response code="201">The todo was created successfully.</response>
    /// <response code="400">The request body is invalid.</response>
    /// <response code="404">The specified list was not found.</response>
    [HttpPost]
    [ProducesResponseType(typeof(TodoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Create(Guid listId, [FromBody] CreateTodoRequest request)
    {
        if (_todoService.GetList(listId) is null)
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "List not found",
                Detail = $"Todo list with ID '{listId}' was not found."
            });

        var todo = _todoService.CreateTodo(listId, request.Title);

        var response = MapToResponse(todo!);
        return CreatedAtAction(nameof(GetById), new { listId, todoId = todo!.Id }, response);
    }

    /// <summary>
    /// Gets all todos in the specified list with optional filtering, sorting, and pagination.
    /// </summary>
    /// <param name="listId">The ID of the todo list.</param>
    /// <param name="status">Filter by status: all, active, or completed.</param>
    /// <param name="page">Page number (must be greater than 0). Default: 1.</param>
    /// <param name="pageSize">Number of items per page (1–100). Default: 10.</param>
    /// <param name="sortBy">Sort field: createdAt, title, or updatedAt. Default: createdAt.</param>
    /// <param name="sortDirection">Sort direction: asc or desc. Default: asc.</param>
    /// <response code="200">Returns the paged list of todos.</response>
    /// <response code="400">One or more query parameters are invalid.</response>
    /// <response code="404">The specified list was not found.</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<TodoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetAll(
        Guid listId,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string sortBy = "createdAt",
        [FromQuery] string sortDirection = "asc")
    {
        if (_todoService.GetList(listId) is null)
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "List not found",
                Detail = $"Todo list with ID '{listId}' was not found."
            });

        // Validate query params
        if (page < 1)
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid parameter",
                Detail = "Page must be greater than 0."
            });

        if (pageSize < 1 || pageSize > 100)
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid parameter",
                Detail = "PageSize must be between 1 and 100."
            });

        if (!ValidSortByValues.Contains(sortBy))
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid parameter",
                Detail = $"SortBy must be one of: {string.Join(", ", ValidSortByValues)}."
            });

        if (!ValidSortDirectionValues.Contains(sortDirection))
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid parameter",
                Detail = "SortDirection must be 'asc' or 'desc'."
            });

        var (items, totalCount) = _todoService.GetTodos(listId, status, page, pageSize, sortBy, sortDirection);

        var response = new PagedResponse<TodoResponse>
        {
            Items = items.Select(MapToResponse).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
        };

        return Ok(response);
    }

    /// <summary>
    /// Gets a specific todo by ID.
    /// </summary>
    /// <param name="listId">The ID of the todo list.</param>
    /// <param name="todoId">The ID of the todo.</param>
    /// <response code="200">Returns the requested todo.</response>
    /// <response code="404">The todo or list was not found.</response>
    [HttpGet("{todoId}")]
    [ProducesResponseType(typeof(TodoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetById(Guid listId, Guid todoId)
    {
        var todo = _todoService.GetTodoById(listId, todoId);
        if (todo is null)
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Todo not found",
                Detail = $"Todo with ID '{todoId}' was not found in list '{listId}'."
            });

        return Ok(MapToResponse(todo));
    }

    /// <summary>
    /// Updates an existing todo.
    /// </summary>
    /// <param name="listId">The ID of the todo list.</param>
    /// <param name="todoId">The ID of the todo to update.</param>
    /// <param name="request">The update request. Both fields are optional for partial updates.</param>
    /// <response code="200">The todo was updated successfully.</response>
    /// <response code="400">The request body is invalid.</response>
    /// <response code="404">The todo or list was not found.</response>
    [HttpPut("{todoId}")]
    [ProducesResponseType(typeof(TodoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Update(Guid listId, Guid todoId, [FromBody] UpdateTodoRequest request)
    {
        var updated = _todoService.UpdateTodo(listId, todoId, request.Title, request.IsCompleted);
        if (updated is null)
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Todo not found",
                Detail = $"Todo with ID '{todoId}' was not found in list '{listId}'."
            });

        return Ok(MapToResponse(updated));
    }

    /// <summary>
    /// Deletes a specific todo.
    /// </summary>
    /// <param name="listId">The ID of the todo list.</param>
    /// <param name="todoId">The ID of the todo to delete.</param>
    /// <response code="204">The todo was deleted successfully.</response>
    /// <response code="404">The todo or list was not found.</response>
    [HttpDelete("{todoId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(Guid listId, Guid todoId)
    {
        var deleted = _todoService.DeleteTodo(listId, todoId);
        if (!deleted)
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Todo not found",
                Detail = $"Todo with ID '{todoId}' was not found in list '{listId}'."
            });

        return NoContent();
    }

    /// <summary>
    /// Marks all todos in the specified list as completed.
    /// </summary>
    /// <param name="listId">The ID of the todo list.</param>
    /// <response code="200">Returns the count of todos that were marked as completed.</response>
    /// <response code="404">The specified list was not found.</response>
    [HttpPut("mark-all-completed")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult MarkAllCompleted(Guid listId)
    {
        if (_todoService.GetList(listId) is null)
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "List not found",
                Detail = $"Todo list with ID '{listId}' was not found."
            });

        var count = _todoService.MarkAllCompleted(listId);
        return Ok(new { count });
    }

    /// <summary>
    /// Deletes all completed todos in the specified list.
    /// </summary>
    /// <param name="listId">The ID of the todo list.</param>
    /// <response code="200">Returns the count of todos that were deleted.</response>
    /// <response code="404">The specified list was not found.</response>
    [HttpDelete("completed")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult DeleteCompleted(Guid listId)
    {
        if (_todoService.GetList(listId) is null)
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "List not found",
                Detail = $"Todo list with ID '{listId}' was not found."
            });

        var count = _todoService.DeleteCompleted(listId);
        return Ok(new { count });
    }

    private static TodoResponse MapToResponse(Models.Todo todo)
    {
        return new TodoResponse
        {
            Id = todo.Id,
            TodoListId = todo.TodoListId,
            Title = todo.Title,
            IsCompleted = todo.IsCompleted,
            CreatedAt = todo.CreatedAt,
            UpdatedAt = todo.UpdatedAt
        };
    }
}
