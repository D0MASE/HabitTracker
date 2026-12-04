using HabitTracker.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HabitTracker.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder
            .HasMany(user => user.Goals)
            .WithOne(goal => goal.User)
            .HasForeignKey(goal => goal.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .Property(user => user.Email)
            .HasMaxLength(255)
            .IsRequired();

        builder
            .HasIndex(user => user.Email)
            .IsUnique();

        builder
            .Property(user => user.PasswordHash)
            .HasMaxLength(500)
            .IsRequired();

        builder
            .Property(user => user.NickName)
            .HasMaxLength(50)
            .IsRequired();

        // Stored as text ("Admin"), so the database is readable and enum numbers can change safely.
        builder
            .Property(user => user.Role)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder
            .Property(user => user.CreatedAt)
            .IsRequired();

        builder
            .HasMany<UserSession>()
            .WithOne(session => session.User)
            .HasForeignKey(session => session.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}