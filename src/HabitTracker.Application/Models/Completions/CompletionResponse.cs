namespace HabitTracker.Application.Models.Completions;

public sealed class CompletionResponse
{
    public int Id { get; init; }
    public int HabitId { get; init; }
    public DateOnly Date { get; init; }
    public string? Note { get; init; }

    public List<LinkDto> Links { get; } = new();
}
