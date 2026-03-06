using System.ComponentModel.DataAnnotations;

namespace EwnTodoApi.DTOs;

public class CreateTodoRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(255, ErrorMessage = "Title must be 255 characters or fewer.")]
    public string Title { get; set; } = string.Empty;
}
