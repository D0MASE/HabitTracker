using HabitTracker.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HabitTracker.Persistence.Configurations;

public sealed class GoalConfiguration : IEntityTypeConfiguration<Goal>
{
    public void Configure(EntityTypeBuilder<Goal> builder)
    {
        builder.ToTable("Goals");
        builder
            .HasMany(goal => goal.Habits)
            .WithOne(habit => habit.Goal)
            .HasForeignKey(habit => habit.GoalId)
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .Property(goal => goal.Name)
            .HasMaxLength(Goal.NameMaxLength)
            .IsRequired();
        builder
            .Property(goal => goal.Description)
            .HasMaxLength(Goal.DescriptionMaxLength);

    }
}
