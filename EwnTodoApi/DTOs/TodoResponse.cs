namespace EwnTodoApi.DTOs;

public class TodoResponse
{
    public Guid Id { get; set; }
    public Guid TodoListId { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
