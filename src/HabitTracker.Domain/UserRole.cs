namespace HabitTracker.Domain;

/// <summary>
/// System roles. Stored in the database as text ("User", "Moderator", "Admin")
/// and written into the JWT "role" claim.
/// </summary>
public enum UserRole
{
    // Regular user: manages only their own goals, habits and completions.
    User = 1,

    // Moderator: additionally sees all users' goals and can remove inappropriate ones.
    Moderator = 2,

    // Administrator: additionally manages users (roles, deletion).
    Admin = 3
}
