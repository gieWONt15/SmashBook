using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmashBook.Web.Data;
using SmashBook.Web.Infrastructure;
using SmashBook.Web.Models;
using SmashBook.Web.Services;
using SmashBook.Web.ViewModels;

namespace SmashBook.Web.Controllers;

/// <summary>Rezerwacje zalogowanego użytkownika: lista, tworzenie, edycja, anulowanie.</summary>
[Authorize]
public class ReservationsController(
    IReservationService reservations,
    ICatalogService catalog,
    AppDbContext db,
    TimeProvider clock) : Controller
{
    private DateTime Now => clock.GetLocalNow().DateTime;

    // GET /Reservations
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var userId = User.GetRequiredUserId();
        var now = Now;

        var items = await db.Reservations
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderBy(r => r.Date)
            .Select(r => new ReservationListItem(
                r.Id,
                r.ServiceId,
                r.Service.Name,
                r.Service.Category.Icon,
                r.TimeSlot.StartTime,
                r.TimeSlot.EndTime,
                r.Status,
                r.TotalPrice,
                r.Notes,
                r.AdminComment,
                (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved) && r.Date > now))
            .ToListAsync(ct);

        return View(new MyReservationsViewModel
        {
            Upcoming = items.Where(i => i.Start >= now && i.Status.IsActive()).ToList(),
            History = items.Where(i => i.Start < now || !i.Status.IsActive()).OrderByDescending(i => i.Start).ToList()
        });
    }

    // GET /rezerwuj/3?date=2026-12-16&slot=120
    [HttpGet]
    public async Task<IActionResult> Create(int? serviceId, DateOnly? date, int? slot, CancellationToken ct)
    {
        var services = await catalog.GetServiceCardsAsync(ct: ct);
        if (services.Count == 0)
        {
            TempData[TempDataKeys.Error] = "Obecnie nie ma usług dostępnych do rezerwacji.";
            return RedirectToAction("Index", "Services");
        }

        var selected = services.FirstOrDefault(s => s.Id == serviceId) ?? services[0];
        return View(new ReservationCreateViewModel
        {
            ServiceId = selected.Id,
            TimeSlotId = slot ?? 0,
            InitialDate = date ?? (selected.NextFreeSlot is { } next ? DateOnly.FromDateTime(next) : (DateOnly?)null),
            Services = services
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReservationCreateViewModel model, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var result = await reservations.CreateAsync(User.GetRequiredUserId(), model.TimeSlotId, model.Notes, ct);
            if (result.Succeeded)
            {
                TempData[TempDataKeys.Success] = "Rezerwacja złożona – czeka na potwierdzenie recepcji. Podsumowanie wysłaliśmy e-mailem.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        model.Services = await catalog.GetServiceCardsAsync(ct: ct);
        model.InitialDate = await GetSlotDateAsync(model.TimeSlotId, ct);
        return View(model);
    }

    // GET /Reservations/Edit/15
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var model = await LoadEditModelAsync(id, ct);
        if (model is null)
        {
            return NotFound();
        }

        if (!model.Status.IsActive() || model.CurrentStart <= Now)
        {
            TempData[TempDataKeys.Error] = "Tej rezerwacji nie można już zmienić.";
            return RedirectToAction(nameof(Index));
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ReservationEditViewModel model, CancellationToken ct)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (ModelState.IsValid)
        {
            var result = await reservations.UpdateAsync(User.GetRequiredUserId(), id, model.TimeSlotId, model.Notes, ct);
            if (result.Succeeded)
            {
                TempData[TempDataKeys.Success] = "Zapisano zmiany w rezerwacji.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        var fresh = await LoadEditModelAsync(id, ct);
        if (fresh is null)
        {
            return NotFound();
        }

        fresh.TimeSlotId = model.TimeSlotId;
        fresh.Notes = model.Notes;
        return View(fresh);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        var result = await reservations.CancelAsync(User.GetRequiredUserId(), id, ct);

        if (result.Succeeded)
        {
            TempData[TempDataKeys.Success] = "Rezerwacja została anulowana.";
        }
        else
        {
            TempData[TempDataKeys.Error] = result.Error;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<DateOnly?> GetSlotDateAsync(int timeSlotId, CancellationToken ct)
    {
        var start = await db.TimeSlots
            .Where(t => t.Id == timeSlotId)
            .Select(t => (DateTime?)t.StartTime)
            .FirstOrDefaultAsync(ct);

        return start is null ? null : DateOnly.FromDateTime(start.Value);
    }

    private async Task<ReservationEditViewModel?> LoadEditModelAsync(int id, CancellationToken ct)
    {
        var userId = User.GetRequiredUserId();
        var reservation = await db.Reservations
            .AsNoTracking()
            .Include(r => r.TimeSlot)
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId, ct);

        if (reservation is null)
        {
            return null;
        }

        var service = await catalog.GetServiceCardAsync(reservation.ServiceId, ct);

        return new ReservationEditViewModel
        {
            Id = reservation.Id,
            ServiceId = reservation.ServiceId,
            TimeSlotId = reservation.TimeSlotId,
            CurrentTimeSlotId = reservation.TimeSlotId,
            Notes = reservation.Notes,
            InitialDate = DateOnly.FromDateTime(reservation.TimeSlot.StartTime),
            CurrentStart = reservation.TimeSlot.StartTime,
            CurrentEnd = reservation.TimeSlot.EndTime,
            Status = reservation.Status,
            Services = service is null ? Array.Empty<ServiceCardViewModel>() : new[] { service }
        };
    }
}
