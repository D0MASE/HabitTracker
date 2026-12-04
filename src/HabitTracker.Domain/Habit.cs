namespace HabitTracker.Domain;

public class Habit
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    // DB column is numeric(6,2), so 9999.99 is the largest value that fits.
    public const decimal RewardMaxValue = 9999.99m;

    public int Id { get; init; }
    public string Name { get; private set; }
    public string? Description { get; private set; }
    public decimal DailyReward { get; private set; }

    // Bonus for completing the habit on all 7 days of a week (Monday-Sunday).
    public decimal? WeeklyReward { get; private set; }

    public int GoalId { get; private set; }
    public Goal Goal { get; private set; } = null!;

    private readonly List<HabitCompletion> _habitCompletions = new();
    public IReadOnlyCollection<HabitCompletion> HabitCompletions => _habitCompletions.AsReadOnly();

    public Habit(int goalId, string name, string? description, decimal dailyReward, decimal? weeklyReward)
    {
        GoalId = CheckGoalId(goalId);
        Name = CheckName(name);
        Description = CheckDescription(description);
        DailyReward = CheckDailyReward(dailyReward);
        WeeklyReward = CheckWeeklyReward(weeklyReward);
    }

    public void ChangeName(string name)
    {
        Name = CheckName(name);
    }

    public void ChangeDescription(string? description)
    {
        Description = CheckDescription(description);
    }

    public void ChangeDailyReward(decimal dailyReward)
    {
        DailyReward = CheckDailyReward(dailyReward);
    }

    public void ChangeWeeklyReward(decimal? weeklyReward)
    {
        WeeklyReward = CheckWeeklyReward(weeklyReward);
    }

    private static int CheckGoalId(int goalId)
    {
        if (goalId <= 0)
        {
            throw new DomainException("Goal id must be positive.");
        }

        return goalId;
    }

    private static string CheckName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Name cannot be empty.");
        }

        name = name.Trim();
        if (name.Length > NameMaxLength)
        {
            throw new DomainException($"Name should be {NameMaxLength} characters or fewer.");
        }

        return name;
    }

    private static string? CheckDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        description = description.Trim();
        if (description.Length > DescriptionMaxLength)
        {
            throw new DomainException($"Description should be {DescriptionMaxLength} characters or fewer.");
        }

        return description;
    }

    private static decimal CheckDailyReward(decimal dailyReward)
    {
        if (dailyReward < 0 || dailyReward > RewardMaxValue)
        {
            throw new DomainException($"Daily reward must be between 0 and {RewardMaxValue}.");
        }

        return dailyReward;
    }

    private static decimal? CheckWeeklyReward(decimal? weeklyReward)
    {
        if (weeklyReward is null)
        {
            return null;
        }

        if (weeklyReward < 0 || weeklyReward > RewardMaxValue)
        {
            throw new DomainException($"Weekly reward must be between 0 and {RewardMaxValue}.");
        }

        return weeklyReward;
    }
}
