using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmashBook.Web.Data;
using SmashBook.Web.Models;

namespace SmashBook.Web.ViewComponents;

/// <summary>Licznik oczekujących rezerwacji w menu panelu administratora.</summary>
public class PendingCountViewComponent(AppDbContext db, TimeProvider clock) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var now = clock.GetLocalNow().DateTime;
        var count = await db.Reservations.CountAsync(r => r.Status == ReservationStatus.Pending && r.Date >= now);
        return View(count);
    }
}
