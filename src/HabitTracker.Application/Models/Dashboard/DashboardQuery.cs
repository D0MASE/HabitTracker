using System.ComponentModel.DataAnnotations;

namespace HabitTracker.Application.Models.Dashboard;

/// <summary>
/// GET /api/dashboard?date=2026-12-04 -> statistics of the week (Mon-Sun) containing that date.
/// </summary>
public sealed class DashboardQuery : IValidatableObject
{
    private static readonly DateOnly MinDate = new(2000, 1, 1);
    private static readonly DateOnly MaxDate = new(2100, 12, 31);

    public DateOnly? Date { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // Without this check, extreme dates (e.g. 9999-12-31) would overflow when calculating the week.
        if (Date < MinDate || Date > MaxDate)
        {
            yield return new ValidationResult(
                $"Date must be between {MinDate:yyyy-MM-dd} and {MaxDate:yyyy-MM-dd}.",
                [nameof(Date)]);
        }
    }
}
