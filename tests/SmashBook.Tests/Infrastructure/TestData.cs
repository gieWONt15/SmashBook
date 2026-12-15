using SmashBook.Web.Data;
using SmashBook.Web.Models;

namespace SmashBook.Tests.Infrastructure;

/// <summary>Fabryka danych testowych. Identyfikatory usług pochodzą z SeedData.</summary>
public static class TestData
{
    public const int ClayCourt = 1;          // 90 zł, 60 min, 1 miejsce
    public const int HardCourt = 2;          // 80 zł, 60 min, 1 miejsce
    public const int GroupTraining = 5;      // 70 zł, 90 min, 4 miejsca
    public const int InactiveGrassCourt = 7; // usługa ukryta

    /// <summary>Wtorek 15.12.2026, godz. 10:00.</summary>
    public static readonly DateTimeOffset Now = new(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);

    public static DateTime LocalNow => Now.DateTime;

    public static AppUser AddUser(AppDbContext db, string id = "user-1")
    {
        var email = $"{id}@smashbook.test";
        var user = new AppUser
        {
            Id = id,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            FirstName = "Jan",
            LastName = "Testowy",
            CreatedAt = LocalNow
        };

        db.Users.Add(user);
        db.SaveChanges();
        return user;
    }

    public static TimeSlot AddSlot(AppDbContext db, int serviceId, DateTime start, int capacity = 1, int durationMinutes = 60)
    {
        var slot = new TimeSlot
        {
            ServiceId = serviceId,
            StartTime = start,
            EndTime = start.AddMinutes(durationMinutes),
            Capacity = capacity
        };

        db.TimeSlots.Add(slot);
        db.SaveChanges();
        return slot;
    }

    public static Reservation AddReservation(AppDbContext db, string userId, TimeSlot slot, ReservationStatus status = ReservationStatus.Pending)
    {
        var reservation = new Reservation
        {
            UserId = userId,
            ServiceId = slot.ServiceId,
            TimeSlotId = slot.Id,
            Date = slot.StartTime,
            Status = status,
            TotalPrice = 90m,
            CreatedAt = LocalNow.AddDays(-1)
        };

        db.Reservations.Add(reservation);
        db.SaveChanges();
        return reservation;
    }
}
