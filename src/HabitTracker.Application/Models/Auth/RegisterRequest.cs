using System.ComponentModel.DataAnnotations;

namespace HabitTracker.Application.Models.Auth;

/// <summary>
/// There is no Role property on purpose: a client cannot register as Admin.
/// Unknown JSON properties (e.g. "role": "Admin") are simply ignored.
/// </summary>
public sealed class RegisterRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [MinLength(8)]
    [MaxLength(100)]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$",
        ErrorMessage = "Password must contain at least one letter and one digit.")]
    public string Password { get; init; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string NickName { get; init; } = string.Empty;
}
