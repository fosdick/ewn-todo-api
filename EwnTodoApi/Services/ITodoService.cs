using EwnTodoApi.Models;

namespace EwnTodoApi.Services;

public interface ITodoService
{
    TodoList CreateList(string name);
    List<TodoList> GetLists();
    TodoList? GetList(Guid listId);

    Todo? CreateTodo(Guid listId, string title);
    (List<Todo> Items, int TotalCount) GetTodos(
        Guid listId,
        string? status = null,
        int page = 1,
        int pageSize = 10,
        string sortBy = "createdAt",
        string sortDirection = "asc");
    Todo? GetTodoById(Guid listId, Guid todoId);
    Todo? UpdateTodo(Guid listId, Guid todoId, string? title, bool? isCompleted);
    int MarkAllCompleted(Guid listId);
    bool DeleteTodo(Guid listId, Guid todoId);
    int DeleteCompleted(Guid listId);
}
