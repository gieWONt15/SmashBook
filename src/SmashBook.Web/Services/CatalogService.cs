using Microsoft.EntityFrameworkCore;
using SmashBook.Web.Data;
using SmashBook.Web.Models;
using SmashBook.Web.ViewModels;

namespace SmashBook.Web.Services;

public sealed class CatalogService(AppDbContext db, TimeProvider clock) : ICatalogService
{
    private DateTime Now => clock.GetLocalNow().DateTime;

    public async Task<IReadOnlyList<ServiceCategory>> GetCategoriesAsync(CancellationToken ct = default) =>
        await db.ServiceCategories
            .AsNoTracking()
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ServiceCardViewModel>> GetServiceCardsAsync(int? categoryId = null, string? query = null, CancellationToken ct = default)
    {
        var services = db.Services.AsNoTracking().Where(s => s.IsActive);

        if (categoryId is not null)
        {
            services = services.Where(s => s.CategoryId == categoryId);
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var pattern = $"%{query.Trim()}%";
            services = services.Where(s => EF.Functions.Like(s.Name, pattern) || EF.Functions.Like(s.Description, pattern));
        }

        var rows = await services
            .OrderBy(s => s.Category.DisplayOrder)
            .ThenBy(s => s.Name)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Description,
                s.Price,
                s.DurationMinutes,
                s.MaxParticipants,
                s.CategoryId,
                CategoryName = s.Category.Name,
                CategoryIcon = s.Category.Icon
            })
            .ToListAsync(ct);

        var nextFree = await GetNextFreeSlotsAsync(rows.Select(r => r.Id).ToList(), ct);

        return rows
            .Select(r => new ServiceCardViewModel(
                r.Id, r.Name, r.Description, r.Price, r.DurationMinutes, r.MaxParticipants,
                r.CategoryId, r.CategoryName, r.CategoryIcon,
                nextFree.TryGetValue(r.Id, out var next) ? next : null))
            .ToList();
    }

    public async Task<ServiceCardViewModel?> GetServiceCardAsync(int serviceId, CancellationToken ct = default)
    {
        var row = await db.Services
            .AsNoTracking()
            .Where(s => s.Id == serviceId && s.IsActive)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Description,
                s.Price,
                s.DurationMinutes,
                s.MaxParticipants,
                s.CategoryId,
                CategoryName = s.Category.Name,
                CategoryIcon = s.Category.Icon
            })
            .FirstOrDefaultAsync(ct);

        if (row is null)
        {
            return null;
        }

        var nextFree = await GetNextFreeSlotsAsync([row.Id], ct);
        return new ServiceCardViewModel(
            row.Id, row.Name, row.Description, row.Price, row.DurationMinutes, row.MaxParticipants,
            row.CategoryId, row.CategoryName, row.CategoryIcon,
            nextFree.TryGetValue(row.Id, out var next) ? next : null);
    }

    public Task<int> CountFreeSlotsAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        var start = from > Now ? from : Now;
        return db.TimeSlots.AsNoTracking().CountAsync(t =>
            t.StartTime > start && t.StartTime < to && t.Service.IsActive &&
            t.Reservations.Count(r => r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved) < t.Capacity, ct);
    }

    /// <summary>Najbliższy wolny termin dla każdej z usług (jedno zapytanie GROUP BY).</summary>
    private async Task<Dictionary<int, DateTime?>> GetNextFreeSlotsAsync(List<int> serviceIds, CancellationToken ct)
    {
        if (serviceIds.Count == 0)
        {
            return new Dictionary<int, DateTime?>();
        }

        var now = Now;
        var rows = await db.TimeSlots
            .AsNoTracking()
            .Where(t => serviceIds.Contains(t.ServiceId) && t.StartTime > now &&
                        t.Reservations.Count(r => r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved) < t.Capacity)
            .GroupBy(t => t.ServiceId)
            .Select(g => new { ServiceId = g.Key, Next = g.Min(t => t.StartTime) })
            .ToListAsync(ct);

        return rows.ToDictionary(x => x.ServiceId, x => (DateTime?)x.Next);
    }
}
