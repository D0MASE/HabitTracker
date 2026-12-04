using HabitTracker.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HabitTracker.Persistence.Configurations;

public sealed class HabitConfiguration : IEntityTypeConfiguration<Habit>
{
    public void Configure(EntityTypeBuilder<Habit> builder)
    {
        builder.ToTable("Habits");

        builder
            .HasMany(habit => habit.HabitCompletions)
            .WithOne(habitCompletion => habitCompletion.Habit)
            .HasForeignKey(habitCompletion => habitCompletion.HabitId)
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .Property(habit => habit.Name)
            .HasMaxLength(Habit.NameMaxLength)
            .IsRequired();

        builder
            .Property(habit => habit.DailyReward)
            .HasPrecision(6, 2)
            .IsRequired();

        builder
            .Property(habit => habit.WeeklyReward)
            .HasPrecision(6, 2);
        builder
            .Property(habit => habit.Description)
            .HasMaxLength(Habit.DescriptionMaxLength);
    }
}
