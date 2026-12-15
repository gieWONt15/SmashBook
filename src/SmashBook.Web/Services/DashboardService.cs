using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SmashBook.Web.Data;
using SmashBook.Web.Models;
using SmashBook.Web.ViewModels.Admin;

namespace SmashBook.Web.Services;

/// <summary>Statystyki panelu administratora.</summary>
public sealed class DashboardService(AppDbContext db, TimeProvider clock) : IDashboardService
{
    private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");

    public async Task<DashboardViewModel> GetAsync(CancellationToken ct = default)
    {
        var now = clock.GetLocalNow().DateTime;
        var today = now.Date;
        var tomorrow = today.AddDays(1);
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var weekEnd = now.AddDays(7);

        var active = db.Reservations.AsNoTracking()
            .Where(r => r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved);

        var activeUpcoming = await active.CountAsync(r => r.Date >= now, ct);
        var pending = await db.Reservations.CountAsync(r => r.Status == ReservationStatus.Pending && r.Date >= now, ct);
        var todayCount = await active.CountAsync(r => r.Date >= today && r.Date < tomorrow, ct);

        // SQLite nie agreguje typu decimal po stronie bazy – sumujemy w pamięci.
        var monthPrices = await db.Reservations.AsNoTracking()
            .Where(r => r.Status == ReservationStatus.Approved && r.Date >= monthStart && r.Date < monthEnd)
            .Select(r => r.TotalPrice)
            .ToListAsync(ct);

        var userRoleId = await db.Roles.Where(r => r.Name == AppRoles.User).Select(r => r.Id).FirstOrDefaultAsync(ct);
        var customers = userRoleId is null ? 0 : await db.UserRoles.CountAsync(ur => ur.RoleId == userRoleId, ct);

        var weekSlots = await db.TimeSlots.AsNoTracking()
            .Where(t => t.StartTime >= now && t.StartTime < weekEnd && t.Service.IsActive)
            .Select(t => new
            {
                t.Capacity,
                Taken = t.Reservations.Count(r => r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved)
            })
            .ToListAsync(ct);

        var weekCapacity = weekSlots.Sum(s => s.Capacity);
        var weekTaken = weekSlots.Sum(s => Math.Min(s.Taken, s.Capacity));

        return new DashboardViewModel
        {
            ActiveReservations = activeUpcoming,
            PendingReservations = pending,
            TodayReservations = todayCount,
            CustomersCount = customers,
            RevenueThisMonth = monthPrices.Sum(),
            UtilizationNext7Days = weekCapacity == 0 ? 0 : (double)weekTaken / weekCapacity,
            FreePlacesNext7Days = weekCapacity - weekTaken,
            Charts = await BuildChartsAsync(today, ct),
            LatestPending = await db.Reservations.AsNoTracking()
                .Where(r => r.Status == ReservationStatus.Pending && r.Date >= now)
                .OrderBy(r => r.Date)
                .Take(6)
                .Select(ReservationProjections.ToAdminRow)
                .ToListAsync(ct),
            TodaySchedule = await active
                .Where(r => r.Date >= today && r.Date < tomorrow)
                .OrderBy(r => r.Date)
                .Take(8)
                .Select(ReservationProjections.ToAdminRow)
                .ToListAsync(ct)
        };
    }

    private async Task<DashboardChartData> BuildChartsAsync(DateTime today, CancellationToken ct)
    {
        const int pastDays = 6;
        const int futureDays = 7;
        var chartStart = today.AddDays(-pastDays);
        var chartEnd = today.AddDays(futureDays + 1);

        var daily = await db.Reservations.AsNoTracking()
            .Where(r => r.Date >= chartStart && r.Date < chartEnd
                        && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved))
            .Select(r => new { r.Date, r.Status })
            .ToListAsync(ct);

        var labels = new List<string>();
        var approved = new List<int>();
        var pending = new List<int>();

        for (var day = chartStart; day < chartEnd; day = day.AddDays(1))
        {
            var next = day.AddDays(1);
            labels.Add(day.ToString("ddd d.MM", Polish));
            approved.Add(daily.Count(r => r.Date >= day && r.Date < next && r.Status == ReservationStatus.Approved));
            pending.Add(daily.Count(r => r.Date >= day && r.Date < next && r.Status == ReservationStatus.Pending));
        }

        var since = today.AddDays(-30);
        var perService = await db.Reservations.AsNoTracking()
            .Where(r => r.Date >= since && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved))
            .GroupBy(r => r.ServiceId)
            .Select(g => new { ServiceId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var names = await db.Services.AsNoTracking().ToDictionaryAsync(s => s.Id, s => s.Name, ct);
        var ordered = perService.OrderByDescending(x => x.Count).ToList();

        return new DashboardChartData
        {
            DayLabels = labels,
            ApprovedPerDay = approved,
            PendingPerDay = pending,
            TodayIndex = pastDays,
            ServiceLabels = ordered.Select(x => names.GetValueOrDefault(x.ServiceId, $"Usługa #{x.ServiceId}")).ToList(),
            ReservationsPerService = ordered.Select(x => x.Count).ToList()
        };
    }
}
