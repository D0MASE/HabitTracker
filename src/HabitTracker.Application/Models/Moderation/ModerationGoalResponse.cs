namespace HabitTracker.Application.Models.Moderation;

public sealed class ModerationGoalResponse
{
    public int Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public int OwnerId { get; init; }
    public required string OwnerNickName { get; init; }

    public List<LinkDto> Links { get; } = new();
}
