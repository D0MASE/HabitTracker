using System.ComponentModel.DataAnnotations;
using HabitTracker.Domain;

namespace HabitTracker.Application.Models.Users;

public sealed class ChangeRoleRequest
{
    // "User", "Moderator" or "Admin". Numbers and unknown names are rejected with 400.
    [Required]
    [EnumDataType(typeof(UserRole))]
    public UserRole? Role { get; init; }
}
