using System.Collections.Concurrent;
using EwnTodoApi.Models;

namespace EwnTodoApi.Services;

public class TodoService : ITodoService
{
    private readonly ConcurrentDictionary<Guid, TodoList> _lists = new();
    private readonly ConcurrentDictionary<Guid, Todo> _todos = new();

    public TodoService()
    {
        // Seed a default list so basic operations work without creating one first
        var defaultList = new TodoList
        {
            Id = Guid.NewGuid(),
            Name = "My Todos",
            CreatedAt = DateTime.UtcNow
        };
        _lists.TryAdd(defaultList.Id, defaultList);
    }

    // ── List operations ──────────────────────────────────────────

    public TodoList CreateList(string name)
    {
        var list = new TodoList
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        _lists.TryAdd(list.Id, list);
        return list;
    }

    public List<TodoList> GetLists()
    {
        return _lists.Values.OrderBy(l => l.CreatedAt).ToList();
    }

    public TodoList? GetList(Guid listId)
    {
        return _lists.GetValueOrDefault(listId);
    }

    // ── Todo operations ──────────────────────────────────────────

    public Todo? CreateTodo(Guid listId, string title)
    {
        if (!_lists.ContainsKey(listId))
            return null;

        var todo = new Todo
        {
            Id = Guid.NewGuid(),
            TodoListId = listId,
            Title = title.Trim(),
            IsCompleted = false,
            CreatedAt = DateTime.UtcNow
        };
        _todos.TryAdd(todo.Id, todo);
        return todo;
    }

    public (List<Todo> Items, int TotalCount) GetTodos(
        Guid listId,
        string? status = null,
        int page = 1,
        int pageSize = 10,
        string sortBy = "createdAt",
        string sortDirection = "asc")
    {
        var query = _todos.Values.Where(t => t.TodoListId == listId).AsEnumerable();

        // Filter by status
        query = status?.ToLowerInvariant() switch
        {
            "active" => query.Where(t => !t.IsCompleted),
            "completed" => query.Where(t => t.IsCompleted),
            _ => query // "all" or null — no filter
        };

        // Sort
        var ascending = !string.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase);

        query = sortBy?.ToLowerInvariant() switch
        {
            "title" => ascending
                ? query.OrderBy(t => t.Title, StringComparer.OrdinalIgnoreCase)
                : query.OrderByDescending(t => t.Title, StringComparer.OrdinalIgnoreCase),
            "updatedAt" or "updatedat" => ascending
                ? query.OrderBy(t => t.UpdatedAt ?? t.CreatedAt)
                : query.OrderByDescending(t => t.UpdatedAt ?? t.CreatedAt),
            _ => ascending // "createdAt" or default
                ? query.OrderBy(t => t.CreatedAt)
                : query.OrderByDescending(t => t.CreatedAt)
        };

        var totalCount = query.Count();
        var items = query.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return (items, totalCount);
    }

    public Todo? GetTodoById(Guid listId, Guid todoId)
    {
        if (_todos.TryGetValue(todoId, out var todo) && todo.TodoListId == listId)
            return todo;

        return null;
    }

    public Todo? UpdateTodo(Guid listId, Guid todoId, string? title, bool? isCompleted)
    {
        if (!_todos.TryGetValue(todoId, out var todo) || todo.TodoListId != listId)
            return null;

        if (title is not null)
            todo.Title = title.Trim();

        if (isCompleted.HasValue)
            todo.IsCompleted = isCompleted.Value;

        todo.UpdatedAt = DateTime.UtcNow;
        return todo;
    }

    public int MarkAllCompleted(Guid listId)
    {
        var count = 0;
        foreach (var todo in _todos.Values.Where(t => t.TodoListId == listId && !t.IsCompleted))
        {
            todo.IsCompleted = true;
            todo.UpdatedAt = DateTime.UtcNow;
            count++;
        }
        return count;
    }

    public bool DeleteTodo(Guid listId, Guid todoId)
    {
        if (_todos.TryGetValue(todoId, out var todo) && todo.TodoListId == listId)
            return _todos.TryRemove(todoId, out _);

        return false;
    }

    public int DeleteCompleted(Guid listId)
    {
        var completed = _todos.Values
            .Where(t => t.TodoListId == listId && t.IsCompleted)
            .ToList();

        var count = 0;
        foreach (var todo in completed)
        {
            if (_todos.TryRemove(todo.Id, out _))
                count++;
        }
        return count;
    }
}
