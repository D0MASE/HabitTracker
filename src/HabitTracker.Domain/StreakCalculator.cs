namespace HabitTracker.Domain;

/// <summary>
/// Streak is derived data: it is calculated from completion dates, never stored.
/// </summary>
public static class StreakCalculator
{
    /// <summary>
    /// Consecutive days ending today. If today is not completed yet,
    /// the streak still counts until the end of the day (ends yesterday).
    /// </summary>
    public static int CurrentStreak(IEnumerable<DateOnly> completionDates, DateOnly today)
    {
        HashSet<DateOnly> dates = completionDates.ToHashSet();

        DateOnly day = dates.Contains(today) ? today : today.AddDays(-1);
        int streak = 0;

        while (dates.Contains(day))
        {
            streak++;
            day = day.AddDays(-1);
        }

        return streak;
    }

    public static int LongestStreak(IEnumerable<DateOnly> completionDates)
    {
        List<DateOnly> dates = completionDates.Distinct().Order().ToList();

        int longest = 0;
        int current = 0;
        DateOnly? previous = null;

        foreach (DateOnly date in dates)
        {
            current = previous.HasValue && date == previous.Value.AddDays(1) ? current + 1 : 1;
            longest = Math.Max(longest, current);
            previous = date;
        }

        return longest;
    }
}
