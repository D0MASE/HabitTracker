using HabitTracker.Domain;

namespace HabitTracker.Application.Models.Users;

public sealed class UserResponse
{
    public int Id { get; init; }
    public required string Email { get; init; }
    public required string NickName { get; init; }
    public UserRole Role { get; init; }
    public DateTime CreatedAt { get; init; }

    public List<LinkDto> Links { get; } = new();

    public static UserResponse From(User user)
    {
        return new UserResponse
        {
            Id = user.Id,
            Email = user.Email,
            NickName = user.NickName,
            Role = user.Role,
            CreatedAt = user.CreatedAt
        };
    }
}
