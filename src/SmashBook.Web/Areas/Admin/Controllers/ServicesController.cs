using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SmashBook.Web.Data;
using SmashBook.Web.Infrastructure;
using SmashBook.Web.Models;
using SmashBook.Web.ViewModels.Admin;

namespace SmashBook.Web.Areas.Admin.Controllers;

/// <summary>CRUD usług w panelu administratora.</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ServicesController(AppDbContext db, TimeProvider clock) : Controller
{
    private const string FormView = "Form";

    // GET /Admin/Services
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var now = clock.GetLocalNow().DateTime;
        var rows = await QueryRows(now).ToListAsync(ct);

        return View(rows);
    }

    // GET /Admin/Services/Create
    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct) =>
        View(FormView, await WithCategoriesAsync(new ServiceFormViewModel(), ct));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceFormViewModel model, CancellationToken ct)
    {
        model.Id = null;
        await ValidateAsync(model, ct);
        if (!ModelState.IsValid)
        {
            return View(FormView, await WithCategoriesAsync(model, ct));
        }

        var service = new Service();
        Apply(model, service);
        db.Services.Add(service);
        await db.SaveChangesAsync(ct);

        TempData[TempDataKeys.Success] = $"Dodano usługę „{service.Name}”. Teraz udostępnij dla niej terminy.";
        return RedirectToAction("Generate", "TimeSlots", new { serviceId = service.Id });
    }

    // GET /Admin/Services/Edit/3
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
        if (service is null)
        {
            return NotFound();
        }

        var model = new ServiceFormViewModel
        {
            Id = service.Id,
            Name = service.Name,
            Description = service.Description,
            Price = service.Price,
            DurationMinutes = service.DurationMinutes,
            MaxParticipants = service.MaxParticipants,
            IsActive = service.IsActive,
            CategoryId = service.CategoryId
        };

        return View(FormView, await WithCategoriesAsync(model, ct));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceFormViewModel model, CancellationToken ct)
    {
        if (model.Id != id)
        {
            return BadRequest();
        }

        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (service is null)
        {
            return NotFound();
        }

        await ValidateAsync(model, ct);
        if (!ModelState.IsValid)
        {
            return View(FormView, await WithCategoriesAsync(model, ct));
        }

        Apply(model, service);
        await db.SaveChangesAsync(ct);

        TempData[TempDataKeys.Success] = $"Zapisano zmiany w usłudze „{service.Name}”.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, CancellationToken ct)
    {
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (service is null)
        {
            return NotFound();
        }

        service.IsActive = !service.IsActive;
        await db.SaveChangesAsync(ct);

        TempData[TempDataKeys.Success] = service.IsActive
            ? $"Usługa „{service.Name}” jest znowu widoczna dla klientów."
            : $"Usługa „{service.Name}” została ukryta. Istniejące rezerwacje pozostają bez zmian.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Admin/Services/Delete/3 – strona potwierdzenia
    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var row = await QueryRows(clock.GetLocalNow().DateTime, id).FirstOrDefaultAsync(ct);
        return row is null ? NotFound() : View(new ServiceDeleteViewModel { Service = row });
    }

    [HttpPost]
    [ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken ct)
    {
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (service is null)
        {
            return NotFound();
        }

        if (await db.Reservations.AnyAsync(r => r.ServiceId == id, ct))
        {
            TempData[TempDataKeys.Error] = $"Usługa „{service.Name}” ma historię rezerwacji – zamiast usuwać, ukryj ją przed klientami.";
            return RedirectToAction(nameof(Index));
        }

        db.Services.Remove(service);
        await db.SaveChangesAsync(ct);

        TempData[TempDataKeys.Success] = $"Usunięto usługę „{service.Name}” wraz z jej terminami.";
        return RedirectToAction(nameof(Index));
    }

    private IQueryable<AdminServiceRow> QueryRows(DateTime now, int? id = null)
    {
        var services = db.Services.AsNoTracking();
        if (id is not null)
        {
            services = services.Where(s => s.Id == id);
        }

        return services
            .OrderBy(s => s.Category.DisplayOrder)
            .ThenBy(s => s.Name)
            .Select(s => new AdminServiceRow(
                s.Id,
                s.Name,
                s.Category.Name,
                s.Category.Icon,
                s.Price,
                s.DurationMinutes,
                s.MaxParticipants,
                s.IsActive,
                s.TimeSlots.Count(t => t.StartTime > now),
                s.Reservations.Count(r => (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved) && r.Date > now),
                s.Reservations.Count()));
    }

    private async Task ValidateAsync(ServiceFormViewModel model, CancellationToken ct)
    {
        var name = model.Name?.Trim() ?? string.Empty;
        if (name.Length > 0 && await db.Services.AnyAsync(s => s.Name == name && s.Id != model.Id, ct))
        {
            ModelState.AddModelError(nameof(model.Name), "Usługa o tej nazwie już istnieje.");
        }

        if (model.CategoryId > 0 && !await db.ServiceCategories.AnyAsync(c => c.Id == model.CategoryId, ct))
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Wybrana kategoria nie istnieje.");
        }
    }

    private async Task<ServiceFormViewModel> WithCategoriesAsync(ServiceFormViewModel model, CancellationToken ct)
    {
        var categories = await db.ServiceCategories.AsNoTracking().OrderBy(c => c.DisplayOrder).ToListAsync(ct);
        model.Categories = categories.Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList();
        return model;
    }

    private static void Apply(ServiceFormViewModel model, Service service)
    {
        service.Name = model.Name.Trim();
        service.Description = model.Description.Trim();
        service.Price = decimal.Round(model.Price ?? 0, 2);
        service.DurationMinutes = model.DurationMinutes;
        service.MaxParticipants = model.MaxParticipants;
        service.IsActive = model.IsActive;
        service.CategoryId = model.CategoryId;
    }
}
