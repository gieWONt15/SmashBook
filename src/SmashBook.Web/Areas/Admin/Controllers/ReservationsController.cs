using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmashBook.Web.Data;
using SmashBook.Web.Infrastructure;
using SmashBook.Web.Models;
using SmashBook.Web.Services;
using SmashBook.Web.ViewModels.Admin;

namespace SmashBook.Web.Areas.Admin.Controllers;

/// <summary>Przegląd wszystkich rezerwacji oraz ich zatwierdzanie i odrzucanie.</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ReservationsController(AppDbContext db, IReservationService reservations, TimeProvider clock) : Controller
{
    private const int PageSize = 20;

    // GET /Admin/Reservations?status=Pending&q=kowalski&upcoming=true&page=1
    public async Task<IActionResult> Index(ReservationStatus? status, string? q, bool upcoming = false, int page = 1, CancellationToken ct = default)
    {
        var now = clock.GetLocalNow().DateTime;
        var query = db.Reservations.AsNoTracking();

        if (upcoming)
        {
            query = query.Where(r => r.Date >= now);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var pattern = $"%{q.Trim()}%";
            query = query.Where(r =>
                EF.Functions.Like(r.User.Email!, pattern) ||
                EF.Functions.Like(r.User.FirstName, pattern) ||
                EF.Functions.Like(r.User.LastName, pattern) ||
                EF.Functions.Like(r.Service.Name, pattern));
        }

        var counts = await query
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, ct);

        if (status is { } selected)
        {
            query = query.Where(r => r.Status == selected);
        }

        var total = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        // Oczekujące i nadchodzące – od najbliższych; pozostałe – od najnowszych.
        var ordered = status == ReservationStatus.Pending || upcoming
            ? query.OrderBy(r => r.Date).ThenBy(r => r.Id)
            : query.OrderByDescending(r => r.Date).ThenByDescending(r => r.Id);

        var items = await ordered
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(ReservationProjections.ToAdminRow)
            .ToListAsync(ct);

        return View(new AdminReservationIndexViewModel
        {
            Status = status,
            Query = q,
            UpcomingOnly = upcoming,
            Counts = counts,
            Items = items,
            Page = page,
            PageSize = PageSize,
            FilteredCount = total
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? comment, string? returnUrl, CancellationToken ct)
    {
        var result = await reservations.ApproveAsync(id, comment, ct);
        return Respond(result, id, ReservationStatus.Approved, "Rezerwacja zatwierdzona – klient otrzymał e-mail.", returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? comment, string? returnUrl, CancellationToken ct)
    {
        var result = await reservations.RejectAsync(id, comment, ct);
        return Respond(result, id, ReservationStatus.Rejected, "Rezerwacja odrzucona – klient otrzymał e-mail.", returnUrl);
    }

    /// <summary>Dla żądań AJAX zwraca JSON, w przeciwnym razie przekierowuje (Post/Redirect/Get).</summary>
    private IActionResult Respond(OperationResult result, int id, ReservationStatus newStatus, string successMessage, string? returnUrl)
    {
        if (Request.IsAjaxRequest())
        {
            return result.Succeeded
                ? Json(new
                {
                    id,
                    status = newStatus.ToString(),
                    label = newStatus.ToDisplayName(),
                    css = newStatus.ToCssModifier(),
                    icon = newStatus.ToIcon(),
                    message = successMessage
                })
                : BadRequest(new { error = result.Error });
        }

        if (result.Succeeded)
        {
            TempData[TempDataKeys.Success] = successMessage;
        }
        else
        {
            TempData[TempDataKeys.Error] = result.Error;
        }

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index), new { status = ReservationStatus.Pending });
    }
}
