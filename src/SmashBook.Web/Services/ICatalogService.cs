using SmashBook.Web.Models;
using SmashBook.Web.ViewModels;

namespace SmashBook.Web.Services;

/// <summary>Zapytania katalogu usług widocznego dla klientów.</summary>
public interface ICatalogService
{
    Task<IReadOnlyList<ServiceCategory>> GetCategoriesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ServiceCardViewModel>> GetServiceCardsAsync(int? categoryId = null, string? query = null, CancellationToken ct = default);

    Task<ServiceCardViewModel?> GetServiceCardAsync(int serviceId, CancellationToken ct = default);

    Task<int> CountFreeSlotsAsync(DateTime from, DateTime to, CancellationToken ct = default);
}
