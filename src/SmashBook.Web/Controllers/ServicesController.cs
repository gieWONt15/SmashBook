using Microsoft.AspNetCore.Mvc;
using SmashBook.Web.Services;
using SmashBook.Web.ViewModels;

namespace SmashBook.Web.Controllers;

/// <summary>Katalog usług dostępny także dla niezalogowanych użytkowników.</summary>
public class ServicesController(ICatalogService catalog, IReservationService reservations, TimeProvider clock) : Controller
{
    private const int DetailsDaysAhead = 5;

    // GET /uslugi?category=1&q=kort
    public async Task<IActionResult> Index(int? category, string? q, CancellationToken ct)
    {
        var model = new ServiceCatalogViewModel
        {
            Categories = await catalog.GetCategoriesAsync(ct),
            Services = await catalog.GetServiceCardsAsync(category, q, ct),
            CategoryId = category,
            Query = q
        };

        return View(model);
    }

    // GET /uslugi/5
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var service = await catalog.GetServiceCardAsync(id, ct);
        if (service is null)
        {
            return NotFound();
        }

        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var days = new List<DayAvailability>();
        for (var offset = 0; offset < DetailsDaysAhead; offset++)
        {
            var date = today.AddDays(offset);
            days.Add(new DayAvailability(date, await reservations.GetSlotsAsync(id, date, ct)));
        }

        var categories = await catalog.GetCategoriesAsync(ct);

        return View(new ServiceDetailsViewModel
        {
            Service = service,
            CategoryDescription = categories.FirstOrDefault(c => c.Id == service.CategoryId)?.Description,
            Days = days
        });
    }
}
