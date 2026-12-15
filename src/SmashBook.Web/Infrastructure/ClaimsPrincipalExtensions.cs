using System.Security.Claims;

namespace SmashBook.Web.Infrastructure;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Zwraca identyfikator zalogowanego użytkownika (claim NameIdentifier).</summary>
    public static string GetRequiredUserId(this ClaimsPrincipal user) =>
        user.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? throw new InvalidOperationException("Brak identyfikatora zalogowanego użytkownika.");
}
