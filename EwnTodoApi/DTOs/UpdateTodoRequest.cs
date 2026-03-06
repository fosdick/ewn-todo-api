using System.ComponentModel.DataAnnotations;

namespace EwnTodoApi.DTOs;

public class UpdateTodoRequest
{
    [MaxLength(255, ErrorMessage = "Title must be 255 characters or fewer.")]
    public string? Title { get; set; }

    public bool? IsCompleted { get; set; }
}
