namespace HabitTracker.Application.Models.Goals;

public sealed class GoalResponse
{
    public int Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }

    public List<LinkDto> Links { get; } = new();
}
