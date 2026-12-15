using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmashBook.Web.Data;
using SmashBook.Web.Infrastructure;
using SmashBook.Web.Models;

namespace SmashBook.Web.Controllers.Api;

/// <summary>
/// Źródło zdarzeń dla kalendarza administratora (FullCalendar).
/// </summary>
[ApiController]
[Route("api/admin/calendar")]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public class CalendarApiController(AppDbContext db) : ControllerBase
{
    private const int MaxRangeDays = 62;

    // GET /api/admin/calendar?start=2026-12-14&end=2026-12-21&serviceId=1
    [HttpGet]
    public async Task<IActionResult> GetEvents([FromQuery] DateOnly? start, [FromQuery] DateOnly? end, [FromQuery] int? serviceId, CancellationToken ct)
    {
        if (start is null || end is null || end <= start || end.Value.DayNumber - start.Value.DayNumber > MaxRangeDays)
        {
            return BadRequest(new { error = "Nieprawidłowy zakres dat." });
        }

        var from = start.Value.ToDateTime(TimeOnly.MinValue);
        var to = end.Value.ToDateTime(TimeOnly.MinValue);

        var query = db.TimeSlots.AsNoTracking().Where(t => t.StartTime >= from && t.StartTime < to);

        // Bez filtra pokazujemy tylko zajęte terminy; po wyborze usługi – także wolne.
        query = serviceId is null
            ? query.Where(t => t.Reservations.Any(r => r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved))
            : query.Where(t => t.ServiceId == serviceId);

        var slots = await query
            .OrderBy(t => t.StartTime)
            .Select(t => new
            {
                t.Id,
                t.StartTime,
                t.EndTime,
                t.Capacity,
                ServiceName = t.Service.Name,
                Reservations = t.Reservations
                    .Where(r => r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved)
                    .Select(r => new { r.Id, Customer = r.User.FirstName + " " + r.User.LastName, r.Status })
                    .ToList()
            })
            .ToListAsync(ct);

        var events = slots.Select(slot =>
        {
            var taken = slot.Reservations.Count;
            var pending = slot.Reservations.Count(r => r.Status == ReservationStatus.Pending);
            var state = taken == 0 ? "free"
                : pending > 0 ? "pending"
                : taken >= slot.Capacity ? "full"
                : "approved";

            return new
            {
                id = slot.Id,
                title = slot.Capacity > 1 ? $"{slot.ServiceName} ({taken}/{slot.Capacity})" : slot.ServiceName,
                start = slot.StartTime.ToString("s", CultureInfo.InvariantCulture),
                end = slot.EndTime.ToString("s", CultureInfo.InvariantCulture),
                extendedProps = new
                {
                    state,
                    service = slot.ServiceName,
                    date = slot.StartTime.ToLongDate(),
                    time = slot.StartTime.ToTimeRange(slot.EndTime),
                    capacity = slot.Capacity,
                    taken,
                    reservations = slot.Reservations.Select(r => new
                    {
                        id = r.Id,
                        customer = r.Customer,
                        status = r.Status.ToDisplayName(),
                        css = r.Status.ToCssModifier()
                    })
                }
            };
        });

        return Ok(events);
    }
}
