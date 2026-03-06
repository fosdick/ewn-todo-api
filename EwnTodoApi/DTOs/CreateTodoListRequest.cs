using System.ComponentModel.DataAnnotations;

namespace EwnTodoApi.DTOs;

public class CreateTodoListRequest
{
    [Required(ErrorMessage = "Name is required.")]
    [MaxLength(100, ErrorMessage = "Name must be 100 characters or fewer.")]
    public string Name { get; set; } = string.Empty;
}
