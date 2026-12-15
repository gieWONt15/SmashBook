using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmashBook.Web.Data;
using SmashBook.Web.Models;
using SmashBook.Web.ViewModels.Admin;

namespace SmashBook.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class CalendarController(AppDbContext db) : Controller
{
    // GET /Admin/Calendar – dane zdarzeń pobiera FullCalendar z /api/admin/calendar
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var services = await db.Services
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new ServiceOption(s.Id, s.Name, s.DurationMinutes, s.MaxParticipants, s.IsActive))
            .ToListAsync(ct);

        return View(services);
    }
}
