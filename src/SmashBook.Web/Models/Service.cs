using System.ComponentModel.DataAnnotations;

namespace SmashBook.Web.Models;

/// <summary>
/// Usługa, którą można zarezerwować (kort, trening, warsztat).
/// </summary>
public class Service
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    public decimal Price { get; set; }

    /// <summary>Długość jednego terminu w minutach.</summary>
    public int DurationMinutes { get; set; } = 60;

    /// <summary>Domyślna liczba miejsc w nowo tworzonych terminach.</summary>
    public int MaxParticipants { get; set; } = 1;

    public bool IsActive { get; set; } = true;

    public int CategoryId { get; set; }
    public ServiceCategory Category { get; set; } = null!;

    public ICollection<TimeSlot> TimeSlots { get; set; } = new List<TimeSlot>();
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
