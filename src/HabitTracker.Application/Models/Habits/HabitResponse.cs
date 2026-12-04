namespace HabitTracker.Application.Models.Habits;

public sealed class HabitResponse
{
    public int Id { get; init; }
    public int GoalId { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public decimal DailyReward { get; init; }
    public decimal? WeeklyReward { get; init; }

    public List<LinkDto> Links { get; } = new();
}
