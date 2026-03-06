using EwnTodoApi.DTOs;
using EwnTodoApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace EwnTodoApi.Controllers;

[ApiController]
[Route("api/v1/lists")]
public class TodoListsController : ControllerBase
{
    private readonly ITodoService _todoService;

    public TodoListsController(ITodoService todoService)
    {
        _todoService = todoService;
    }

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
