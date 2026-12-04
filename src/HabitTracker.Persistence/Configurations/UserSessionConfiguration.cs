using HabitTracker.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HabitTracker.Persistence.Configurations;

public sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    // SHA-256 written as hex = 64 characters.
    private const int HashLength = 64;

    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("UserSessions");

        // The id is created in the constructor (Guid v7), not by the database.
        builder.Property(session => session.Id).ValueGeneratedNever();

        builder
            .Property(session => session.RefreshTokenHash)
            .HasMaxLength(HashLength)
            .IsRequired();

        builder
            .Property(session => session.PreviousRefreshTokenHash)
            .HasMaxLength(HashLength);

        builder
            .Property(session => session.RevokedReason)
            .HasMaxLength(100);

        // Refresh requests look the session up by token hash.
        builder.HasIndex(session => session.RefreshTokenHash).IsUnique();
        builder.HasIndex(session => session.PreviousRefreshTokenHash);
        builder.HasIndex(session => session.UserId);
    }
}
