using HabitTracker.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HabitTracker.Persistence.Configurations;

public sealed class HabitCompletionConfiguration : IEntityTypeConfiguration<HabitCompletion>
{
    public void Configure(EntityTypeBuilder<HabitCompletion> builder)
    {
        builder.ToTable("HabitCompletions");

        builder
            .HasIndex(completion => new { completion.HabitId, completion.Date })
            .IsUnique();
        builder
            .Property(completion => completion.Note)
            .HasMaxLength(HabitCompletion.NoteMaxLength);
    }
}
