using HabitTracker.Application.Interfaces;
using HabitTracker.Domain;
using HabitTracker.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.Persistence.Seeding;

/// <summary>
/// Fills the database with test accounts (one per role) and meaningful demo data:
/// demo user - 5 goals, 10 habits and ~200 completions over the last 4 weeks;
/// second user - 1 goal (to show that users cannot see each other's data).
/// Safe to run on every start: existing accounts are not duplicated.
/// </summary>
internal static class DatabaseSeeder
{
    public const string DemoUserEmail = "demo@habittracker.lt";

    // Lab 1 had no login, so the demo user was created with this placeholder instead of a real hash.
    private const string Lab1PlaceholderHash = "lab1-demo-user-without-login";

    private const int DaysOfHistory = 28;

    private static readonly (string Email, string NickName, UserRole Role)[] SeedAccounts =
    [
        (DemoUserEmail, "Demo", UserRole.User),
        ("jonas@habittracker.lt", "Jonas", UserRole.User),
        ("moderatorius@habittracker.lt", "Moderatorius", UserRole.Moderator),
        ("admin@habittracker.lt", "Administratorius", UserRole.Admin)
    ];

    public static async Task SeedAsync(
        HabitTrackerDbContext dbContext, IPasswordHasher passwordHasher, string seedPassword,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        foreach (var account in SeedAccounts)
        {
            User? user = await dbContext.Users
                .FirstOrDefaultAsync(existing => existing.Email == account.Email, cancellationToken);

            if (user is not null)
            {
                if (user.PasswordHash == Lab1PlaceholderHash)
                {
                    user.ChangePasswordHash(passwordHasher.Hash(seedPassword));
                    await dbContext.SaveChangesAsync(cancellationToken);
                }

                continue;
            }

            user = new User(account.Email, passwordHasher.Hash(seedPassword), account.NickName);
            user.ChangeRole(account.Role);
            dbContext.Users.Add(user);
            await dbContext.SaveChangesAsync(cancellationToken);

            if (account.Email == DemoUserEmail)
            {
                await AddGoalsAsync(dbContext, user.Id, SeedGoals, cancellationToken);
            }
            else if (account.Role == UserRole.User)
            {
                await AddGoalsAsync(dbContext, user.Id, SecondUserGoals, cancellationToken);
            }
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task AddGoalsAsync(
        HabitTrackerDbContext dbContext, int userId, SeedGoal[] seedGoals, CancellationToken cancellationToken)
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);

        foreach (SeedGoal seedGoal in seedGoals)
        {
            Goal goal = new Goal(userId, seedGoal.Name, seedGoal.Description);
            dbContext.Goals.Add(goal);
            await dbContext.SaveChangesAsync(cancellationToken);

            foreach (SeedHabit seedHabit in seedGoal.Habits)
            {
                Habit habit = new Habit(
                    goal.Id, seedHabit.Name, seedHabit.Description, seedHabit.DailyReward, seedHabit.WeeklyReward);
                dbContext.Habits.Add(habit);
                await dbContext.SaveChangesAsync(cancellationToken);

                AddCompletions(dbContext, habit.Id, seedHabit, today);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static void AddCompletions(HabitTrackerDbContext dbContext, int habitId, SeedHabit seedHabit, DateOnly today)
    {
        int noteIndex = 0;

        // daysAgo = 0 is today, 1 is yesterday, ...
        for (int daysAgo = 0; daysAgo < DaysOfHistory; daysAgo++)
        {
            if (!seedHabit.IsDoneDaysAgo(daysAgo))
            {
                continue;
            }

            // Every third completion gets a note, so some have a note and some don't.
            string? note = null;
            if (daysAgo % 3 == 0)
            {
                note = seedHabit.Notes[noteIndex % seedHabit.Notes.Length];
                noteIndex++;
            }

            dbContext.HabitCompletions.Add(new HabitCompletion(habitId, today.AddDays(-daysAgo), note));
        }
    }

    private sealed record SeedGoal(string Name, string? Description, SeedHabit[] Habits);

    private sealed record SeedHabit(
        string Name,
        string? Description,
        decimal DailyReward,
        decimal? WeeklyReward,
        Func<int, bool> IsDoneDaysAgo,
        string[] Notes);

    private static readonly SeedGoal[] SeedGoals =
    [
        new SeedGoal(
            "Perskaityti 24 knygas per metus",
            "Kas mėnesį perskaityti po dvi knygas ir užsirašyti svarbiausias mintis.",
            [
                new SeedHabit(
                    "Skaityti 30 minučių",
                    "Skaityti popierinę arba elektroninę knygą prieš miegą.",
                    2.00m, 5.00m,
                    daysAgo => daysAgo != 13 && daysAgo != 21,
                    ["Perskaityti 25 puslapiai.", "Baigtas skyrius apie įpročius.", "Skaičiau traukinyje."]),
                new SeedHabit(
                    "Užsirašyti perskaitytos knygos mintis",
                    "Į užrašų knygutę įrašyti bent tris mintis iš perskaitytos dalies.",
                    1.00m, null,
                    daysAgo => daysAgo % 2 == 0,
                    ["Užrašytos 3 citatos.", "Trumpa skyriaus santrauka.", "Idėja projektui."])
            ]),
        new SeedGoal(
            "Pasiruošti pusmaratoniui",
            "Iki gegužės nubėgti 21 km be sustojimo.",
            [
                new SeedHabit(
                    "Bėgimo treniruotė",
                    "Lengvas bėgimas arba intervalai pagal treniruočių planą.",
                    3.00m, 10.00m,
                    daysAgo => daysAgo % 7 is 0 or 2 or 4 or 5,
                    ["Nubėgta 6 km per 34 min.", "Intervalai 6 x 400 m.", "Ilgas bėgimas 12 km."]),
                new SeedHabit(
                    "Tempimo pratimai",
                    "15 minučių tempimo po treniruotės arba vakare.",
                    1.00m, 3.00m,
                    daysAgo => daysAgo < 9 || daysAgo % 3 != 0,
                    ["Tempimas po bėgimo.", "Jogos kompleksas 15 min."])
            ]),
        new SeedGoal(
            "Išmokti ispanų kalbą B1 lygiu",
            "Kalbėti laisvai buitinėmis temomis prieš kelionę į Ispaniją.",
            [
                new SeedHabit(
                    "Ispanų kalbos pamoka",
                    "Viena pamoka programėlėje arba su mokytoju.",
                    1.50m, 4.00m,
                    daysAgo => daysAgo % 5 != 4,
                    ["Tema: kelionės ir viešbutis.", "Pratimai su būtuoju laiku.", "Pokalbis su mokytoju 30 min."]),
                new SeedHabit(
                    "Išmokti 10 naujų žodžių",
                    "Kortelių programėlėje pakartoti ir išmokti naujus žodžius.",
                    1.00m, null,
                    daysAgo => daysAgo % 4 != 1,
                    ["Žodžiai apie maistą.", "Veiksmažodžiai: ir, venir, hacer."])
            ]),
        new SeedGoal(
            "Sutvarkyti miego režimą",
            "Miegoti bent 7 valandas ir keltis tuo pačiu metu.",
            [
                new SeedHabit(
                    "Atsigulti iki 23:00",
                    "Išjungti kompiuterį ir eiti miegoti ne vėliau kaip 23 valandą.",
                    2.00m, 6.00m,
                    daysAgo => daysAgo is not (6 or 7 or 13 or 14 or 20),
                    ["Užmigau 22:40.", "Atsiguliau 22:55."]),
                new SeedHabit(
                    "Valanda be telefono prieš miegą",
                    "Paskutinę valandą prieš miegą nenaudoti telefono.",
                    1.50m, null,
                    daysAgo => daysAgo % 3 != 2,
                    ["Vietoj telefono skaičiau knygą.", "Telefonas paliktas kitame kambaryje."])
            ]),
        new SeedGoal(
            "Sutaupyti kelionei į Japoniją",
            "Iki kitų metų rudens sukaupti 3000 eurų kelionei.",
            [
                new SeedHabit(
                    "Atidėti 5 eurus į taupymo sąskaitą",
                    "Kasdien pervesti 5 eurus į atskirą taupymo sąskaitą.",
                    1.00m, 3.00m,
                    daysAgo => true,
                    ["Pervesta 5 €.", "Pervesta 5 € + 10 € papildomai."]),
                new SeedHabit(
                    "Diena be impulsyvių pirkinių",
                    "Nepirkti nieko, kas nebuvo sąraše.",
                    2.00m, 5.00m,
                    daysAgo => daysAgo % 6 != 3,
                    ["Atsisakiau kavos išsinešti.", "Nupirkau tik tai, kas buvo sąraše."])
            ])
    ];

    private static readonly SeedGoal[] SecondUserGoals =
    [
        new SeedGoal(
            "Išmokti programuoti C#",
            "Kasdien spręsti po vieną užduotį.",
            [
                new SeedHabit(
                    "Išspręsti vieną užduotį",
                    "Viena užduotis iš uždavinyno arba LeetCode.",
                    2.00m, 5.00m,
                    daysAgo => daysAgo % 2 == 0,
                    ["Užduotis apie masyvus.", "Rekursija."])
            ])
    ];
}
