using System.ComponentModel.DataAnnotations;

namespace SmashBook.Web.Models;

/// <summary>
/// Rezerwacja terminu złożona przez użytkownika.
/// </summary>
public class Reservation
{
    public int Id { get; set; }

    /// <summary>Data i godzina rozpoczęcia (kopia <see cref="TimeSlot.StartTime"/> ułatwiająca zapytania).</summary>
    public DateTime Date { get; set; }

    public string UserId { get; set; } = string.Empty;
    public AppUser User { get; set; } = null!;

    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;

    public int TimeSlotId { get; set; }
    public TimeSlot TimeSlot { get; set; } = null!;

    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

    [MaxLength(500)]
    public string? Notes { get; set; }

    [MaxLength(500)]
    public string? AdminComment { get; set; }

    /// <summary>Cena usługi zapamiętana w chwili rezerwacji.</summary>
    public decimal TotalPrice { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
