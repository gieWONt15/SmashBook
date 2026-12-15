using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using SmashBook.Web.Infrastructure;
using SmashBook.Web.Services;

namespace SmashBook.Web.Controllers.Api;

/// <summary>
/// REST API dostępności usług – wykorzystywane przez formularz rezerwacji (fetch/AJAX).
/// </summary>
[ApiController]
[Route("api/services")]
[Produces("application/json")]
public class ServicesApiController(
    ICatalogService catalog,
    IReservationService reservations,
    TimeProvider clock) : ControllerBase
{
    private const int MaxRangeDays = 92;

    // GET /api/services
    [HttpGet]
    public async Task<IActionResult> GetServices(CancellationToken ct)
    {
        var services = await catalog.GetServiceCardsAsync(ct: ct);
        return Ok(services.Select(s => new
        {
            s.Id,
            s.Name,
            s.CategoryName,
            s.Price,
            PriceLabel = s.Price.ToPln(),
            s.DurationMinutes,
            s.MaxParticipants,
            s.NextFreeSlot
        }));
    }

    // GET /api/services/1/dates?from=2026-12-15&to=2027-01-15
    [HttpGet("{id:int}/dates")]
    public async Task<IActionResult> GetAvailableDates(int id, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var start = from ?? today;
        var end = to ?? today.AddDays(30);

        if (end < start || end.DayNumber - start.DayNumber > MaxRangeDays)
        {
            return BadRequest(new { error = $"Zakres dat musi być poprawny i nie dłuższy niż {MaxRangeDays} dni." });
        }

        var dates = await reservations.GetAvailableDatesAsync(id, start, end, ct);
        return Ok(dates.Select(d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
    }

    // GET /api/services/1/slots?date=2026-12-16
    [HttpGet("{id:int}/slots")]
    public async Task<IActionResult> GetSlots(int id, [FromQuery] DateOnly? date, CancellationToken ct)
    {
        if (date is null)
        {
            return BadRequest(new { error = "Podaj datę w formacie RRRR-MM-DD." });
        }

        var slots = await reservations.GetSlotsAsync(id, date.Value, ct);
        return Ok(slots.Select(s => new
        {
            s.Id,
            Start = s.Start.ToString("s", CultureInfo.InvariantCulture),
            End = s.End.ToString("s", CultureInfo.InvariantCulture),
            Label = s.Start.ToTimeRange(s.End),
            Time = s.Start.ToHourMinute(),
            s.Capacity,
            s.Free,
            Available = s.IsAvailable
        }));
    }
}
