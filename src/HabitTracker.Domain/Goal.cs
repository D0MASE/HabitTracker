namespace HabitTracker.Domain;

public class Goal
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    public int Id { get; init; }
    public string Name { get; private set; }
    public string? Description { get; private set; }

    public int UserId { get; private set; }
    public User User { get; private set; } = null!;

    private readonly List<Habit> _habits = new();
    public IReadOnlyCollection<Habit> Habits => _habits.AsReadOnly();

    public Goal(int userId, string name, string? description)
    {
        UserId = CheckUserId(userId);
        Name = CheckName(name);
        Description = CheckDescription(description);
    }

    public void ChangeName(string name)
    {
        Name = CheckName(name);
    }

    public void ChangeDescription(string? description)
    {
        Description = CheckDescription(description);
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

    private static int CheckUserId(int userId)
    {
        if (userId <= 0)
        {
            throw new DomainException("User id must be positive.");
        }

        return userId;
    }
}
