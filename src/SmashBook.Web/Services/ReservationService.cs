using Microsoft.EntityFrameworkCore;
using SmashBook.Web.Data;
using SmashBook.Web.Models;
using SmashBook.Web.Services.Email;

namespace SmashBook.Web.Services;

public sealed class ReservationService(
    AppDbContext db,
    IReservationNotifier notifier,
    TimeProvider clock) : IReservationService
{
    private const int NotesMaxLength = 500;

    private DateTime Now => clock.GetLocalNow().DateTime;

    public async Task<IReadOnlyList<SlotAvailability>> GetSlotsAsync(int serviceId, DateOnly date, CancellationToken ct = default)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var now = Now;

        return await db.TimeSlots
            .AsNoTracking()
            .Where(t => t.ServiceId == serviceId && t.StartTime >= dayStart && t.StartTime < dayEnd && t.StartTime > now)
            .OrderBy(t => t.StartTime)
            .Select(t => new SlotAvailability(
                t.Id,
                t.StartTime,
                t.EndTime,
                t.Capacity,
                t.Reservations.Count(r => r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved)))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DateOnly>> GetAvailableDatesAsync(int serviceId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var rangeStart = from.ToDateTime(TimeOnly.MinValue);
        var rangeEnd = to.ToDateTime(TimeOnly.MinValue).AddDays(1);
        var now = Now;

        var starts = await db.TimeSlots
            .AsNoTracking()
            .Where(t => t.ServiceId == serviceId
                        && t.Service.IsActive
                        && t.StartTime >= rangeStart && t.StartTime < rangeEnd && t.StartTime > now
                        && t.Reservations.Count(r => r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved) < t.Capacity)
            .Select(t => t.StartTime)
            .ToListAsync(ct);

        return starts.Select(DateOnly.FromDateTime).Distinct().Order().ToList();
    }

    public async Task<OperationResult> CreateAsync(string userId, int timeSlotId, string? notes, CancellationToken ct = default)
    {
        var slot = await db.TimeSlots
            .Include(t => t.Service)
            .FirstOrDefaultAsync(t => t.Id == timeSlotId, ct);

        var slotError = await ValidateSlotAsync(slot, ct);
        if (slotError is not null)
        {
            return OperationResult.Failure(slotError);
        }

        var alreadyBooked = await db.Reservations.AnyAsync(r =>
            r.TimeSlotId == timeSlotId && r.UserId == userId &&
            (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved), ct);

        if (alreadyBooked)
        {
            return OperationResult.Failure("Masz już rezerwację w tym terminie.");
        }

        var reservation = new Reservation
        {
            UserId = userId,
            ServiceId = slot!.ServiceId,
            TimeSlotId = slot.Id,
            Date = slot.StartTime,
            Status = ReservationStatus.Pending,
            Notes = NormalizeNotes(notes),
            TotalPrice = slot.Service.Price,
            CreatedAt = Now
        };

        db.Reservations.Add(reservation);
        await db.SaveChangesAsync(ct);

        await notifier.ReservationCreatedAsync(reservation.Id, ct);
        return OperationResult.Success(reservation.Id);
    }

    public async Task<OperationResult> UpdateAsync(string userId, int reservationId, int timeSlotId, string? notes, CancellationToken ct = default)
    {
        var reservation = await db.Reservations
            .FirstOrDefaultAsync(r => r.Id == reservationId && r.UserId == userId, ct);

        if (reservation is null)
        {
            return OperationResult.Failure("Nie znaleziono rezerwacji.");
        }

        if (!reservation.Status.IsActive())
        {
            return OperationResult.Failure("Można edytować tylko rezerwacje oczekujące lub zatwierdzone.");
        }

        if (reservation.Date <= Now)
        {
            return OperationResult.Failure("Nie można edytować rezerwacji, która już się rozpoczęła.");
        }

        var rescheduled = false;
        if (timeSlotId != reservation.TimeSlotId)
        {
            var slot = await db.TimeSlots
                .Include(t => t.Service)
                .FirstOrDefaultAsync(t => t.Id == timeSlotId, ct);

            if (slot is not null && slot.ServiceId != reservation.ServiceId)
            {
                return OperationResult.Failure("Nowy termin musi dotyczyć tej samej usługi.");
            }

            var slotError = await ValidateSlotAsync(slot, ct);
            if (slotError is not null)
            {
                return OperationResult.Failure(slotError);
            }

            reservation.TimeSlotId = slot!.Id;
            reservation.Date = slot.StartTime;
            // Zmiana terminu wymaga ponownego zatwierdzenia przez administratora.
            reservation.Status = ReservationStatus.Pending;
            reservation.AdminComment = null;
            rescheduled = true;
        }

        reservation.Notes = NormalizeNotes(notes);
        reservation.UpdatedAt = Now;
        await db.SaveChangesAsync(ct);

        if (rescheduled)
        {
            await notifier.ReservationRescheduledAsync(reservation.Id, ct);
        }

        return OperationResult.Success(reservation.Id);
    }

    public async Task<OperationResult> CancelAsync(string userId, int reservationId, CancellationToken ct = default)
    {
        var reservation = await db.Reservations
            .FirstOrDefaultAsync(r => r.Id == reservationId && r.UserId == userId, ct);

        if (reservation is null)
        {
            return OperationResult.Failure("Nie znaleziono rezerwacji.");
        }

        if (!reservation.Status.IsActive())
        {
            return OperationResult.Failure("Ta rezerwacja jest już anulowana lub odrzucona.");
        }

        if (reservation.Date <= Now)
        {
            return OperationResult.Failure("Nie można anulować rezerwacji, która już się rozpoczęła.");
        }

        reservation.Status = ReservationStatus.Cancelled;
        reservation.UpdatedAt = Now;
        await db.SaveChangesAsync(ct);

        await notifier.ReservationCancelledAsync(reservation.Id, ct);
        return OperationResult.Success(reservation.Id);
    }

    public Task<OperationResult> ApproveAsync(int reservationId, string? comment, CancellationToken ct = default) =>
        ChangeStatusAsync(reservationId, ReservationStatus.Approved, comment, ct);

    public Task<OperationResult> RejectAsync(int reservationId, string? comment, CancellationToken ct = default) =>
        ChangeStatusAsync(reservationId, ReservationStatus.Rejected, comment, ct);

    private async Task<OperationResult> ChangeStatusAsync(int reservationId, ReservationStatus newStatus, string? comment, CancellationToken ct)
    {
        var reservation = await db.Reservations
            .Include(r => r.TimeSlot)
            .FirstOrDefaultAsync(r => r.Id == reservationId, ct);

        if (reservation is null)
        {
            return OperationResult.Failure("Nie znaleziono rezerwacji.");
        }

        if (reservation.Status != ReservationStatus.Pending)
        {
            return OperationResult.Failure(
                $"Rezerwacja ma status „{reservation.Status.ToDisplayName()}” – decyzję można podjąć tylko dla oczekujących.");
        }

        if (newStatus == ReservationStatus.Approved)
        {
            var approved = await db.Reservations.CountAsync(r =>
                r.TimeSlotId == reservation.TimeSlotId && r.Status == ReservationStatus.Approved, ct);

            if (approved >= reservation.TimeSlot.Capacity)
            {
                return OperationResult.Failure("W tym terminie nie ma już wolnych miejsc do zatwierdzenia.");
            }
        }

        reservation.Status = newStatus;
        reservation.AdminComment = NormalizeNotes(comment);
        reservation.UpdatedAt = Now;
        await db.SaveChangesAsync(ct);

        await notifier.ReservationStatusChangedAsync(reservation.Id, ct);
        return OperationResult.Success(reservation.Id);
    }

    /// <summary>Wspólne warunki przyjęcia rezerwacji na dany termin.</summary>
    private async Task<string?> ValidateSlotAsync(TimeSlot? slot, CancellationToken ct)
    {
        if (slot is null)
        {
            return "Wybrany termin nie istnieje.";
        }

        if (!slot.Service.IsActive)
        {
            return "Ta usługa jest obecnie niedostępna.";
        }

        if (slot.StartTime <= Now)
        {
            return "Nie można zarezerwować terminu z przeszłości.";
        }

        var taken = await db.Reservations.CountAsync(r =>
            r.TimeSlotId == slot.Id &&
            (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved), ct);

        return taken >= slot.Capacity
            ? "Ten termin jest już w pełni zarezerwowany. Wybierz inną godzinę."
            : null;
    }

    private static string? NormalizeNotes(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length > NotesMaxLength ? trimmed[..NotesMaxLength] : trimmed;
    }
}
