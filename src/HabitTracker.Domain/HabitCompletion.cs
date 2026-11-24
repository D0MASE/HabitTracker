namespace HabitTracker.Domain;

public class HabitCompletion
{
    public const int NoteMaxLength = 500;

    public int Id { get; init; }
    public DateOnly Date { get; init; }
    public string? Note { get; private set; }

    public int HabitId { get; private set; }
    public Habit Habit { get; private set; } = null!;

    internal HabitCompletion(DateOnly date, Habit habit, string? note)
    {
        Date = CheckDate(date);
        Habit = CheckHabit(habit);
        Note = CheckNote(note);
    }
    private HabitCompletion(DateOnly date)
    {
        Date = date;
    }

    private DateOnly CheckDate(DateOnly date)
    {
        if (date > DateOnly.FromDateTime(DateTime.Today))
            throw new ArgumentException("Date can't be selected in the future");
        return date;
    }
    private Habit CheckHabit(Habit habit)
    {
        ArgumentNullException.ThrowIfNull(habit);
        return habit;
    }
    private string? CheckNote(string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            return null;
        }
        note = note.Trim();

        if (note.Length > NoteMaxLength)
        {
            throw new ArgumentException($"Note should be { NoteMaxLength } characters and lower");
        }
        return note;
    }
}
