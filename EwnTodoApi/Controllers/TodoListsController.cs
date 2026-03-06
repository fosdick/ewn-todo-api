using Asp.Versioning;
using EwnTodoApi.DTOs;
using EwnTodoApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace EwnTodoApi.Controllers;

/// <summary>
/// Manages todo lists.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/lists")]
public class TodoListsController : ControllerBase
{
    private readonly ITodoService _todoService;

    public TodoListsController(ITodoService todoService)
    {
        _todoService = todoService;
    }

    /// <summary>
    /// Creates a new todo list.
    /// </summary>
    /// <param name="request">The list creation request containing the list name.</param>
    /// <response code="201">The list was created successfully.</response>
    /// <response code="400">The request body is invalid.</response>
    [HttpPost]
    [ProducesResponseType(typeof(TodoListResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult Create([FromBody] CreateTodoListRequest request)
    {
        var list = _todoService.CreateList(request.Name);

        var response = new TodoListResponse
        {
            Id = list.Id,
            Name = list.Name,
            CreatedAt = list.CreatedAt
        };

        return CreatedAtAction(nameof(GetAll), new { }, response);
    }

    /// <summary>
    /// Gets all todo lists.
    /// </summary>
    /// <response code="200">Returns all todo lists.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<TodoListResponse>), StatusCodes.Status200OK)]
    public IActionResult GetAll()
    {
        var lists = _todoService.GetLists();

        var response = lists.Select(l => new TodoListResponse
        {
            Id = l.Id,
            Name = l.Name,
            CreatedAt = l.CreatedAt
        }).ToList();

        return Ok(response);
    }
}
