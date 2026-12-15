using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace SmashBook.Web.Models;

/// <summary>
/// Użytkownik systemu rozszerzający konto ASP.NET Core Identity o dane osobowe.
/// </summary>
public class AppUser : IdentityUser
{
    [MaxLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string LastName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

    [NotMapped]
    public string FullName => $"{FirstName} {LastName}".Trim();
}
