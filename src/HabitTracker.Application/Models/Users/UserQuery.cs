using System.ComponentModel.DataAnnotations;
using HabitTracker.Domain;

namespace HabitTracker.Application.Models.Users;

/// <summary>GET /api/admin/users?search=jonas&amp;role=Moderator&amp;page=1</summary>
public sealed class UserQuery : PageQuery
{
    [MaxLength(255)]
    public string? Search { get; init; }

    [EnumDataType(typeof(UserRole))]
    public UserRole? Role { get; init; }
}
