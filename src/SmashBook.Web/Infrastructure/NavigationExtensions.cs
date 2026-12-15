using Microsoft.AspNetCore.Mvc.Rendering;

namespace SmashBook.Web.Infrastructure;

public static class NavigationExtensions
{
    /// <summary>Zwraca "active", jeśli bieżące żądanie trafiło do wskazanego kontrolera (i akcji).</summary>
    public static string ActiveClass(this IHtmlHelper html, string controller, string? action = null, string area = "")
    {
        var values = html.ViewContext.RouteData.Values;
        var currentArea = values["area"] as string ?? string.Empty;
        var currentController = values["controller"] as string;
        var currentAction = values["action"] as string;

        var matches = string.Equals(currentArea, area, StringComparison.OrdinalIgnoreCase)
                      && string.Equals(currentController, controller, StringComparison.OrdinalIgnoreCase)
                      && (action is null || string.Equals(currentAction, action, StringComparison.OrdinalIgnoreCase));

        return matches ? "active" : string.Empty;
    }
}
