using System.ComponentModel.DataAnnotations;

namespace SmashBook.Web.Models;

/// <summary>
/// Kategoria usług klubu (np. korty, treningi, warsztaty).
/// </summary>
public class ServiceCategory
{
    public int Id { get; set; }

    [MaxLength(60)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Description { get; set; }

    /// <summary>Nazwa ikony Bootstrap Icons, np. "bi-grid-3x3".</summary>
    [MaxLength(40)]
    public string Icon { get; set; } = "bi-circle";

    public int DisplayOrder { get; set; }

    public ICollection<Service> Services { get; set; } = new List<Service>();
}
