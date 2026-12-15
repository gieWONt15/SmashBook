using System.Linq.Expressions;
using SmashBook.Web.Models;
using SmashBook.Web.ViewModels.Admin;

namespace SmashBook.Web.Services;

/// <summary>Projekcje LINQ tłumaczone przez EF Core na SQL (pobierane są tylko potrzebne kolumny).</summary>
public static class ReservationProjections
{
    public static readonly Expression<Func<Reservation, AdminReservationRow>> ToAdminRow = r => new AdminReservationRow(
        r.Id,
        r.User.FirstName + " " + r.User.LastName,
        r.User.Email ?? string.Empty,
        r.Service.Name,
        r.TimeSlot.StartTime,
        r.TimeSlot.EndTime,
        r.Status,
        r.TotalPrice,
        r.Notes,
        r.AdminComment,
        r.CreatedAt);
}
