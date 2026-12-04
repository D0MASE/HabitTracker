using System.ComponentModel.DataAnnotations;
using HabitTracker.Domain;

namespace HabitTracker.Application.Models.Completions;

public sealed class CreateCompletionRequest
{
    // Format: "2026-12-04"
    [Required]
    public DateOnly? Date { get; init; }

    [MaxLength(HabitCompletion.NoteMaxLength)]
    public string? Note { get; init; }
}
