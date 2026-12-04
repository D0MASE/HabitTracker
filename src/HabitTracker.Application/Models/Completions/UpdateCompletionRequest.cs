using System.ComponentModel.DataAnnotations;
using HabitTracker.Domain;

namespace HabitTracker.Application.Models.Completions;

public sealed class UpdateCompletionRequest
{
    [Required]
    public DateOnly? Date { get; init; }

    [MaxLength(HabitCompletion.NoteMaxLength)]
    public string? Note { get; init; }
}
