namespace HabitTracker.Domain;

public class HabitCompletion
{
    public const int NoteMaxLength = 500;

    public int Id { get; init; }
    public DateOnly Date { get; private set; }
    public string? Note { get; private set; }

    public int HabitId { get; private set; }
    public Habit Habit { get; private set; } = null!;

    public HabitCompletion(int habitId, DateOnly date, string? note)
    {
        HabitId = CheckHabitId(habitId);
        Date = CheckDate(date);
        Note = CheckNote(note);
    }

    // Used only by EF Core when reading rows from the database.
    private HabitCompletion(DateOnly date)
    {
        Date = date;
    }

    public void ChangeDate(DateOnly date)
    {
        Date = CheckDate(date);
    }

    public void ChangeNote(string? note)
    {
        Note = CheckNote(note);
    }

    private static int CheckHabitId(int habitId)
    {
        if (habitId <= 0)
        {
            throw new DomainException("Habit id must be positive.");
        }

        return habitId;
    }

    private static DateOnly CheckDate(DateOnly date)
    {
        if (date > DateOnly.FromDateTime(DateTime.Today))
        {
            throw new DomainException("Date can't be in the future.");
        }

        return date;
    }

    private static string? CheckNote(string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            return null;
        }

        note = note.Trim();
        if (note.Length > NoteMaxLength)
        {
            throw new DomainException($"Note should be {NoteMaxLength} characters or fewer.");
        }

        return note;
    }
}
