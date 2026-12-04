using System.ComponentModel.DataAnnotations;

namespace HabitTracker.Application.Models.Completions;

/// <summary>
/// GET .../completions?from=2026-11-01&amp;to=2026-11-30
/// </summary>
public sealed class CompletionQuery : PageQuery, IValidatableObject
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From > To)
        {
            yield return new ValidationResult(
                "From can't be later than To.",
                [nameof(From), nameof(To)]);
        }
    }
}
