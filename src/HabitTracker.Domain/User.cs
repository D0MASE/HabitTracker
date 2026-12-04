namespace HabitTracker.Domain;

public class User
{
    public int Id { get; init; }
    public string Email { get; private set; }
    public string PasswordHash { get; private set; }
    public string NickName { get; private set; }
    public UserRole Role { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private readonly List<Goal> _goals = new();

    public IReadOnlyCollection<Goal> Goals => _goals.AsReadOnly();

    // New accounts always get the lowest role. A role can only be raised by an admin (ChangeRole),
    // never by the user during registration -> no privilege escalation.
    public User(string email, string passwordHash, string nickName)
    {
        Email = NormalizeEmail(email);
        PasswordHash = CheckPasswordHash(passwordHash);
        NickName = CheckNickName(nickName);
        Role = UserRole.User;
        CreatedAt = DateTime.UtcNow;
    }

    public void ChangeRole(UserRole role)
    {
        if (!Enum.IsDefined(role))
        {
            throw new DomainException("Unknown role.");
        }

        Role = role;
    }

    public void ChangePasswordHash(string passwordHash)
    {
        PasswordHash = CheckPasswordHash(passwordHash);
    }

    public void ChangeEmail(string newEmail)
    {
        Email = NormalizeEmail(newEmail);
    }

    public void ChangeNickName(string nickName)
    {
        NickName = CheckNickName(nickName);
    }
    private string NormalizeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new DomainException("Email cannot be null or whitespace.");
        }
        email = email.Trim().ToLowerInvariant();

        if (!System.Net.Mail.MailAddress.TryCreate(email, out _))
            throw new DomainException("Invalid email format.");

        return email;
    }

    private string CheckNickName(string nickName)
    {
        if (string.IsNullOrWhiteSpace(nickName))
            throw new DomainException("Nickname cannot be empty.");

        return nickName.Trim();
    }
    private string CheckPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("Password cannot be null or whitespace.");
        }
        return passwordHash;
    }
}
