using Microsoft.EntityFrameworkCore;
using SmashBook.Web.Data;
using SmashBook.Web.Infrastructure;
using SmashBook.Web.Models;

namespace SmashBook.Web.Services;

public sealed class TimeSlotService(AppDbContext db, TimeProvider clock) : ITimeSlotService
{
    public const int MaxSlotsPerGeneration = 600;
    public const int MaxGenerationRangeDays = 92;

    private DateTime Now => clock.GetLocalNow().DateTime;

    public async Task<OperationResult> CreateAsync(int serviceId, DateTime start, int capacity, CancellationToken ct = default)
    {
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == serviceId, ct);
        if (service is null)
        {
            return OperationResult.Failure("Wybrana usługa nie istnieje.");
        }

        if (start <= Now)
        {
            return OperationResult.Failure("Termin musi rozpoczynać się w przyszłości.");
        }

        if (capacity < 1)
        {
            return OperationResult.Failure("Liczba miejsc musi być większa od zera.");
        }

        var end = start.AddMinutes(service.DurationMinutes);
        var overlapping = await db.TimeSlots
            .AsNoTracking()
            .Where(t => t.ServiceId == serviceId && t.StartTime < end && start < t.EndTime)
            .OrderBy(t => t.StartTime)
            .FirstOrDefaultAsync(ct);

        if (overlapping is not null)
        {
            return OperationResult.Failure(
                $"Termin nakłada się na istniejący termin {overlapping.StartTime.ToShortDate()} {overlapping.StartTime.ToTimeRange(overlapping.EndTime)}.");
        }

        var slot = new TimeSlot { ServiceId = serviceId, StartTime = start, EndTime = end, Capacity = capacity };
        db.TimeSlots.Add(slot);
        await db.SaveChangesAsync(ct);

        return OperationResult.Success(slot.Id);
    }

    public async Task<SlotGenerationResult> GenerateAsync(SlotGenerationRequest request, CancellationToken ct = default)
    {
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == request.ServiceId, ct);
        if (service is null)
        {
            return new SlotGenerationResult(0, 0, "Wybrana usługa nie istnieje.");
        }

        if (request.To < request.From)
        {
            return new SlotGenerationResult(0, 0, "Data końcowa nie może być wcześniejsza niż początkowa.");
        }

        if (request.To.DayNumber - request.From.DayNumber > MaxGenerationRangeDays)
        {
            return new SlotGenerationResult(0, 0, $"Jednorazowo można wygenerować terminy na maksymalnie {MaxGenerationRangeDays} dni.");
        }

        if (request.DayEnd <= request.DayStart)
        {
            return new SlotGenerationResult(0, 0, "Godzina zakończenia musi być późniejsza niż godzina rozpoczęcia.");
        }

        if (request.Days.Count == 0)
        {
            return new SlotGenerationResult(0, 0, "Zaznacz co najmniej jeden dzień tygodnia.");
        }

        var rangeStart = request.From.ToDateTime(TimeOnly.MinValue);
        var rangeEnd = request.To.ToDateTime(TimeOnly.MinValue).AddDays(1);

        var existing = await db.TimeSlots
            .AsNoTracking()
            .Where(t => t.ServiceId == request.ServiceId && t.StartTime < rangeEnd && t.EndTime > rangeStart)
            .Select(t => new { t.StartTime, t.EndTime })
            .ToListAsync(ct);

        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var now = Now;
        var created = new List<TimeSlot>();
        var skipped = 0;

        for (var day = request.From; day <= request.To; day = day.AddDays(1))
        {
            if (!request.Days.Contains(day.DayOfWeek))
            {
                continue;
            }

            for (var start = day.ToDateTime(request.DayStart); start + duration <= day.ToDateTime(request.DayEnd); start += duration)
            {
                if (start <= now)
                {
                    continue;
                }

                var end = start + duration;
                var collides = existing.Any(e => e.StartTime < end && start < e.EndTime);
                if (collides)
                {
                    skipped++;
                    continue;
                }

                created.Add(new TimeSlot
                {
                    ServiceId = service.Id,
                    StartTime = start,
                    EndTime = end,
                    Capacity = request.Capacity
                });
            }
        }

        if (created.Count > MaxSlotsPerGeneration)
        {
            return new SlotGenerationResult(0, 0,
                $"Generator utworzyłby {created.Count} terminów – maksymalnie {MaxSlotsPerGeneration} naraz. Zawęź zakres dat lub godzin.");
        }

        db.TimeSlots.AddRange(created);
        await db.SaveChangesAsync(ct);

        return new SlotGenerationResult(created.Count, skipped);
    }

    public async Task<OperationResult> DeleteAsync(int timeSlotId, CancellationToken ct = default)
    {
        var slot = await db.TimeSlots
            .Include(t => t.Reservations)
            .FirstOrDefaultAsync(t => t.Id == timeSlotId, ct);

        if (slot is null)
        {
            return OperationResult.Failure("Termin nie istnieje.");
        }

        if (slot.Reservations.Any(r => r.Status.IsActive()))
        {
            return OperationResult.Failure("Nie można usunąć terminu z aktywnymi rezerwacjami. Najpierw je odrzuć.");
        }

        if (slot.Reservations.Count > 0)
        {
            return OperationResult.Failure("Termin ma historię rezerwacji, dlatego pozostaje w systemie.");
        }

        db.TimeSlots.Remove(slot);
        await db.SaveChangesAsync(ct);
        return OperationResult.Success(timeSlotId);
    }
}
