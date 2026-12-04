using System.ComponentModel.DataAnnotations;

namespace HabitTracker.Application.Models.Auth;

public sealed class LoginRequest
{
    [Required]
    [MaxLength(255)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Password { get; init; } = string.Empty;
}
