using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmashBook.Web.Data;
using SmashBook.Web.Infrastructure;
using SmashBook.Web.Models;
using SmashBook.Web.Services;
using SmashBook.Web.ViewModels.Admin;

namespace SmashBook.Web.Areas.Admin.Controllers;

/// <summary>Zarządzanie terminami dostępnymi do rezerwacji.</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class TimeSlotsController(AppDbContext db, ITimeSlotService timeSlots, TimeProvider clock) : Controller
{
    private const int PageSize = 25;

    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    // GET /Admin/TimeSlots?serviceId=1&from=2026-12-15&to=2026-12-22&page=2
    public async Task<IActionResult> Index(int? serviceId, DateOnly? from, DateOnly? to, int page = 1, CancellationToken ct = default)
    {
        var start = from ?? Today;
        var end = to ?? start.AddDays(7);
        if (end < start)
        {
            end = start;
        }

        var rangeStart = start.ToDateTime(TimeOnly.MinValue);
        var rangeEnd = end.ToDateTime(TimeOnly.MinValue).AddDays(1);

        var query = db.TimeSlots.AsNoTracking().Where(t => t.StartTime >= rangeStart && t.StartTime < rangeEnd);
        if (serviceId is not null)
        {
            query = query.Where(t => t.ServiceId == serviceId);
        }

        var total = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var slots = await query
            .OrderBy(t => t.StartTime)
            .ThenBy(t => t.Service.Name)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(t => new TimeSlotRow(
                t.Id,
                t.ServiceId,
                t.Service.Name,
                t.StartTime,
                t.EndTime,
                t.Capacity,
                t.Reservations.Count(r => r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved),
                t.Reservations.Count()))
            .ToListAsync(ct);

        return View(new TimeSlotIndexViewModel
        {
            ServiceId = serviceId,
            From = start,
            To = end,
            Services = await GetServiceOptionsAsync(ct),
            Slots = slots,
            Page = page,
            PageSize = PageSize,
            FilteredCount = total
        });
    }

    // GET /Admin/TimeSlots/Create?serviceId=1
    [HttpGet]
    public async Task<IActionResult> Create(int? serviceId, CancellationToken ct)
    {
        var services = await GetServiceOptionsAsync(ct);
        var selected = services.FirstOrDefault(s => s.Id == serviceId) ?? services.FirstOrDefault();

        return View(new TimeSlotCreateViewModel
        {
            ServiceId = selected?.Id ?? 0,
            Date = Today.AddDays(1),
            StartTime = new TimeOnly(8, 0),
            Capacity = selected?.MaxParticipants ?? 1,
            Services = services
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TimeSlotCreateViewModel model, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var start = model.Date!.Value.ToDateTime(model.StartTime!.Value);
            var result = await timeSlots.CreateAsync(model.ServiceId, start, model.Capacity, ct);
            if (result.Succeeded)
            {
                TempData[TempDataKeys.Success] = $"Dodano termin {start.ToShortDate()} o {start.ToHourMinute()}.";
                return RedirectToAction(nameof(Index), new { serviceId = model.ServiceId, from = model.Date.Value.ToString("yyyy-MM-dd") });
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        model.Services = await GetServiceOptionsAsync(ct);
        return View(model);
    }

    // GET /Admin/TimeSlots/Generate?serviceId=1
    [HttpGet]
    public async Task<IActionResult> Generate(int? serviceId, CancellationToken ct)
    {
        var services = await GetServiceOptionsAsync(ct);
        var selected = services.FirstOrDefault(s => s.Id == serviceId) ?? services.FirstOrDefault();
        var tomorrow = Today.AddDays(1);

        return View(new TimeSlotGenerateViewModel
        {
            ServiceId = selected?.Id ?? 0,
            From = tomorrow,
            To = tomorrow.AddDays(13),
            DayStart = new TimeOnly(8, 0),
            DayEnd = new TimeOnly(21, 0),
            Capacity = selected?.MaxParticipants ?? 1,
            Days = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday],
            Services = services
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate(TimeSlotGenerateViewModel model, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var request = new SlotGenerationRequest(
                model.ServiceId,
                model.From!.Value,
                model.To!.Value,
                model.Days,
                model.DayStart!.Value,
                model.DayEnd!.Value,
                model.Capacity);

            var result = await timeSlots.GenerateAsync(request, ct);
            if (result.Succeeded)
            {
                var message = $"Utworzono {result.Created.Plural("termin", "terminy", "terminów")}.";
                if (result.SkippedOverlapping > 0)
                {
                    message += $" Pominięto {result.SkippedOverlapping} kolidujących z istniejącymi.";
                }

                TempData[result.Created > 0 ? TempDataKeys.Success : TempDataKeys.Error] = message;
                return RedirectToAction(nameof(Index), new
                {
                    serviceId = model.ServiceId,
                    from = model.From.Value.ToString("yyyy-MM-dd"),
                    to = model.To.Value.ToString("yyyy-MM-dd")
                });
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        model.Services = await GetServiceOptionsAsync(ct);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? returnUrl, CancellationToken ct)
    {
        var result = await timeSlots.DeleteAsync(id, ct);
        if (result.Succeeded)
        {
            TempData[TempDataKeys.Success] = "Termin został usunięty.";
        }
        else
        {
            TempData[TempDataKeys.Error] = result.Error;
        }

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }

    private async Task<IReadOnlyList<ServiceOption>> GetServiceOptionsAsync(CancellationToken ct) =>
        await db.Services
            .AsNoTracking()
            .OrderByDescending(s => s.IsActive)
            .ThenBy(s => s.Name)
            .Select(s => new ServiceOption(s.Id, s.Name, s.DurationMinutes, s.MaxParticipants, s.IsActive))
            .ToListAsync(ct);
}
