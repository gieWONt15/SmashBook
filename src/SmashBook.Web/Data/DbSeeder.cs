using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmashBook.Web.Models;

namespace SmashBook.Web.Data;

/// <summary>
/// Przygotowuje bazę przy starcie aplikacji: stosuje migracje, tworzy role,
/// konto administratora oraz (opcjonalnie) dane demonstracyjne.
/// </summary>
public static class DbSeeder
{
    private static readonly (string Email, string FirstName, string LastName)[] DemoCustomers =
    [
        ("jan.kowalski@smashbook.test", "Jan", "Kowalski"),
        ("ola.wisniewska@smashbook.test", "Aleksandra", "Wiśniewska"),
        ("piotr.zielinski@smashbook.test", "Piotr", "Zieliński"),
        ("marta.lewandowska@smashbook.test", "Marta", "Lewandowska"),
        ("tomasz.wojcik@smashbook.test", "Tomasz", "Wójcik")
    ];

    private static readonly string[] SampleNotes =
    [
        "Poproszę o nowe piłki.",
        "Gramy debla, będą 4 osoby.",
        "Pierwszy raz w klubie – proszę o krótkie wprowadzenie.",
        "Chciałbym popracować nad bekhendem.",
        "Możliwe 5 minut spóźnienia."
    ];

    public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var config = services.GetRequiredService<IConfiguration>();
        var clock = services.GetRequiredService<TimeProvider>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("SmashBook.DbSeeder");

        await db.Database.MigrateAsync(ct);

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { AppRoles.Admin, AppRoles.User })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var userManager = services.GetRequiredService<UserManager<AppUser>>();
        var now = clock.GetLocalNow().DateTime;

        await EnsureUserAsync(userManager, logger, now,
            email: config["Seed:AdminEmail"] ?? "admin@smashbook.test",
            password: config["Seed:AdminPassword"] ?? "Admin123!",
            firstName: "Anna", lastName: "Nowak", role: AppRoles.Admin);

        if (!config.GetValue("Seed:DemoData", true))
        {
            return;
        }

        var demoPassword = config["Seed:DemoPassword"] ?? "User123!";
        var customers = new List<AppUser>();
        foreach (var (email, firstName, lastName) in DemoCustomers)
        {
            customers.Add(await EnsureUserAsync(userManager, logger, now, email, demoPassword, firstName, lastName, AppRoles.User));
        }

        if (!await db.TimeSlots.AnyAsync(ct))
        {
            await SeedTimeSlotsAsync(db, DateOnly.FromDateTime(now), ct);
            logger.LogInformation("Utworzono demonstracyjne terminy.");
        }

        if (!await db.Reservations.AnyAsync(ct))
        {
            await SeedReservationsAsync(db, customers, now, ct);
            logger.LogInformation("Utworzono demonstracyjne rezerwacje.");
        }
    }

    private static async Task<AppUser> EnsureUserAsync(
        UserManager<AppUser> userManager, ILogger logger, DateTime now,
        string email, string password, string firstName, string lastName, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new AppUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName,
                CreatedAt = now
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Nie udało się utworzyć konta {email}: {errors}");
            }

            logger.LogInformation("Utworzono konto {Email} ({Role}).", email, role);
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }

    private static async Task SeedTimeSlotsAsync(AppDbContext db, DateOnly today, CancellationToken ct)
    {
        var services = await db.Services.AsNoTracking().Where(s => s.IsActive).ToListAsync(ct);
        var slots = new List<TimeSlot>();

        for (var day = today.AddDays(-14); day <= today.AddDays(21); day = day.AddDays(1))
        {
            foreach (var service in services)
            {
                foreach (var start in DemoSchedule(service.Id, day.DayOfWeek))
                {
                    var startTime = day.ToDateTime(start);
                    slots.Add(new TimeSlot
                    {
                        ServiceId = service.Id,
                        StartTime = startTime,
                        EndTime = startTime.AddMinutes(service.DurationMinutes),
                        Capacity = service.MaxParticipants
                    });
                }
            }
        }

        db.TimeSlots.AddRange(slots);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Przykładowy grafik klubu dla danych demonstracyjnych.</summary>
    private static IEnumerable<TimeOnly> DemoSchedule(int serviceId, DayOfWeek day)
    {
        var weekend = day is DayOfWeek.Saturday or DayOfWeek.Sunday;

        switch (serviceId)
        {
            case 1:
            case 2:
            case 3:
            {
                var firstHour = weekend ? 9 : 8;
                var lastHour = weekend ? 18 : 20;
                for (var hour = firstHour; hour <= lastHour; hour++)
                {
                    yield return new TimeOnly(hour, 0);
                }
                break;
            }
            case 4:
            {
                if (day == DayOfWeek.Sunday)
                {
                    yield break;
                }

                var hours = weekend ? new[] { 10, 11, 12 } : new[] { 16, 17, 18, 19 };
                foreach (var hour in hours)
                {
                    yield return new TimeOnly(hour, 0);
                }
                break;
            }
            case 5:
            {
                if (day is DayOfWeek.Tuesday or DayOfWeek.Thursday)
                {
                    yield return new TimeOnly(18, 0);
                }
                else if (day == DayOfWeek.Saturday)
                {
                    yield return new TimeOnly(10, 30);
                }
                break;
            }
            case 6:
            {
                if (day == DayOfWeek.Saturday)
                {
                    yield return new TimeOnly(14, 0);
                }
                break;
            }
        }
    }

    private static async Task SeedReservationsAsync(AppDbContext db, IReadOnlyList<AppUser> customers, DateTime now, CancellationToken ct)
    {
        var random = new Random(2026);
        var from = now.Date.AddDays(-14);
        var to = now.Date.AddDays(10);

        var slots = await db.TimeSlots
            .Include(t => t.Service)
            .Where(t => t.StartTime >= from && t.StartTime < to)
            .OrderBy(t => t.StartTime)
            .ToListAsync(ct);

        var reservations = new List<Reservation>();
        var reservedSlotIds = new HashSet<int>();

        // Stały zestaw rezerwacji konta demonstracyjnego (Jan Kowalski) – czytelne zrzuty ekranu.
        var jan = customers[0];
        void AddFixed(int serviceId, DateTime notBefore, ReservationStatus status, string? notes)
        {
            var slot = slots.FirstOrDefault(s => s.ServiceId == serviceId && s.StartTime >= notBefore && !reservedSlotIds.Contains(s.Id));
            if (slot is null)
            {
                return;
            }

            reservedSlotIds.Add(slot.Id);
            reservations.Add(CreateReservation(slot, jan, status, notes, now, random));
        }

        AddFixed(1, now.Date.AddDays(1).AddHours(18), ReservationStatus.Approved, "Gramy singla, poproszę o nowe piłki.");
        AddFixed(4, now.Date.AddDays(3).AddHours(17), ReservationStatus.Pending, "Chciałbym popracować nad serwisem.");
        AddFixed(5, now.Date.AddDays(2), ReservationStatus.Pending, null);
        AddFixed(2, now.Date.AddDays(-3).AddHours(19), ReservationStatus.Approved, null);
        AddFixed(3, now.Date.AddDays(-7).AddHours(10), ReservationStatus.Cancelled, null);

        foreach (var slot in slots)
        {
            if (reservedSlotIds.Contains(slot.Id))
            {
                continue;
            }

            var isGroup = slot.Capacity > 1;
            var evening = slot.StartTime.Hour >= 17;
            var chance = isGroup ? 0.85 : evening ? 0.45 : 0.15;
            if (random.NextDouble() > chance)
            {
                continue;
            }

            var count = isGroup ? random.Next(1, slot.Capacity) : 1;
            var users = customers.Skip(1).OrderBy(_ => random.Next()).Take(count);
            foreach (var user in users)
            {
                var status = PickStatus(slot.StartTime, now, random);
                var notes = random.NextDouble() < 0.3 ? SampleNotes[random.Next(SampleNotes.Length)] : null;
                reservations.Add(CreateReservation(slot, user, status, notes, now, random));
            }
        }

        db.Reservations.AddRange(reservations);
        await db.SaveChangesAsync(ct);
    }

    private static Reservation CreateReservation(TimeSlot slot, AppUser user, ReservationStatus status, string? notes, DateTime now, Random random)
    {
        var createdAt = slot.StartTime.AddDays(-random.Next(1, 8)).AddHours(-random.Next(0, 10));
        if (createdAt > now)
        {
            createdAt = now.AddHours(-random.Next(1, 48));
        }

        return new Reservation
        {
            UserId = user.Id,
            ServiceId = slot.ServiceId,
            TimeSlotId = slot.Id,
            Date = slot.StartTime,
            Status = status,
            Notes = notes,
            AdminComment = status == ReservationStatus.Rejected ? "Kort wyłączony z powodu prac konserwacyjnych." : null,
            TotalPrice = slot.Service.Price,
            CreatedAt = createdAt,
            UpdatedAt = status == ReservationStatus.Pending ? null : createdAt.AddHours(random.Next(1, 12))
        };
    }

    private static ReservationStatus PickStatus(DateTime start, DateTime now, Random random)
    {
        var roll = random.NextDouble();
        if (start < now)
        {
            return roll < 0.82 ? ReservationStatus.Approved
                : roll < 0.93 ? ReservationStatus.Cancelled
                : ReservationStatus.Rejected;
        }

        if (start < now.AddDays(2))
        {
            return roll < 0.6 ? ReservationStatus.Approved
                : roll < 0.92 ? ReservationStatus.Pending
                : ReservationStatus.Cancelled;
        }

        return roll < 0.35 ? ReservationStatus.Approved
            : roll < 0.95 ? ReservationStatus.Pending
            : ReservationStatus.Cancelled;
    }
}
