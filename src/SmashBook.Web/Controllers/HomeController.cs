using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SmashBook.Web.Services;
using SmashBook.Web.ViewModels;

namespace SmashBook.Web.Controllers;

public class HomeController(ICatalogService catalog, TimeProvider clock) : Controller
{
    /// <summary>Identyfikator kategorii "Korty" z danych słownikowych (SeedData).</summary>
    private const int CourtsCategoryId = 1;

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var now = clock.GetLocalNow().DateTime;
        var services = await catalog.GetServiceCardsAsync(ct: ct);

        var model = new HomeViewModel
        {
            Featured = services,
            FreeSlotsToday = await catalog.CountFreeSlotsAsync(now, now.Date.AddDays(1), ct),
            NextFreeCourt = services
                .Where(s => s.CategoryId == CourtsCategoryId)
                .Select(s => s.NextFreeSlot)
                .Min()
        };

        return View(model);
    }

    public IActionResult HttpStatus(int code)
    {
        Response.StatusCode = code is >= 400 and <= 599 ? code : 404;
        return View(Response.StatusCode);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
